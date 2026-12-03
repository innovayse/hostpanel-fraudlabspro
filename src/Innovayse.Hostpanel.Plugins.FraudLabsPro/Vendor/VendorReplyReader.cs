using System.Globalization;
using System.Text.Json;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Domain;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Vendor;

/// <summary>
/// Reads FraudLabs Pro answers. Every field is checked; anything unexpected is <see cref="VendorFault.InvalidReply"/>,
/// which the caller treats as "hold the order", never as approval.
/// </summary>
public static class VendorReplyReader
{
    /// <summary>The longest transaction id accepted.</summary>
    private const int MaxTransactionIdLength = 64;

    /// <summary>The member of an answer holding the transaction id.</summary>
    private const string IdMember = "fraudlabspro_id";

    /// <summary>The member of a screen answer holding the score.</summary>
    private const string ScoreMember = "fraudlabspro_score";

    /// <summary>The member of a screen answer holding the status.</summary>
    private const string StatusMember = "fraudlabspro_status";

    /// <summary>The member of a screen answer holding the IP geolocation object.</summary>
    private const string GeolocationMember = "ip_geolocation";

    /// <summary>The member holding an error object (not in the vendor reference; see the README).</summary>
    private const string ErrorMember = "error";

    /// <summary>The member of the error object holding the code (not in the vendor reference; see the README).</summary>
    private const string ErrorCodeMember = "error_code";

    /// <summary>Reads a Screen Order answer.</summary>
    /// <param name="reply">The answer.</param>
    /// <returns>The screening result.</returns>
    /// <exception cref="FraudLabsProException">Thrown for an error answer or an answer that cannot be read.</exception>
    public static VendorScreenResult ReadScreen(VendorReply reply)
    {
        ArgumentNullException.ThrowIfNull(reply);

        using var document = Parse(reply);
        var root = document.RootElement;
        ThrowOnError(reply, root);

        var id = ReadTransactionId(root);
        if (!root.TryGetProperty(ScoreMember, out var scoreElement)
            || scoreElement.ValueKind != JsonValueKind.Number
            || !scoreElement.TryGetInt32(out var score)
            || score is < ScoreThresholds.MinScore or > ScoreThresholds.MaxScore)
        {
            throw new FraudLabsProException(VendorFault.InvalidReply);
        }

        if (!root.TryGetProperty(StatusMember, out var statusElement) || statusElement.ValueKind != JsonValueKind.String)
        {
            throw new FraudLabsProException(VendorFault.InvalidReply);
        }

        var status = statusElement.GetString() switch
        {
            "APPROVE" => VendorStatus.Approve,
            "REVIEW" => VendorStatus.Review,
            "REJECT" => VendorStatus.Reject,
            _ => throw new FraudLabsProException(VendorFault.InvalidReply),
        };

        return new VendorScreenResult(id, score, status) with
        {
            IpCountry = ReadIpCountry(root),
            IsProxy = root.TryGetProperty(GeolocationMember, out var geo)
                && geo.ValueKind == JsonValueKind.Object
                && geo.TryGetProperty("is_proxy", out var proxy)
                && proxy.ValueKind == JsonValueKind.True,
        };
    }

    /// <summary>Reads <c>ip_geolocation.country_code</c>; anything but two ASCII letters is no country.</summary>
    /// <param name="root">The parsed body.</param>
    /// <returns>The upper-case code, or <see langword="null"/>.</returns>
    private static string? ReadIpCountry(JsonElement root)
    {
        if (!root.TryGetProperty(GeolocationMember, out var geo)
            || geo.ValueKind != JsonValueKind.Object
            || !geo.TryGetProperty("country_code", out var code)
            || code.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = code.GetString();
        return text is { Length: 2 } && text.All(char.IsAsciiLetter) ? text.ToUpperInvariant() : null;
    }

    /// <summary>Reads a Feedback Order answer.</summary>
    /// <param name="reply">The answer.</param>
    /// <param name="decision">The decision that was sent.</param>
    /// <returns>Whether the vendor recorded it now or already had it.</returns>
    /// <exception cref="FraudLabsProException">Thrown for any other error answer or an answer that cannot be read.</exception>
    public static FeedbackOutcome ReadFeedback(VendorReply reply, ReviewDecision decision)
    {
        ArgumentNullException.ThrowIfNull(reply);

        using var document = Parse(reply);
        var root = document.RootElement;
        var code = ReadErrorCode(root);
        var sameDecision = (code == VendorErrorCodes.AlreadyApproved && decision == ReviewDecision.Approve)
            || (code == VendorErrorCodes.AlreadyRejected && decision == ReviewDecision.Reject);
        if (sameDecision)
        {
            return FeedbackOutcome.AlreadyRecorded;
        }

        ThrowOnError(reply, root);
        ReadTransactionId(root);
        return FeedbackOutcome.Recorded;
    }

    /// <summary>Reads a Get Order Result answer for a transaction that does not exist, to judge the key.</summary>
    /// <param name="reply">The answer.</param>
    /// <returns>What the answer says about the key.</returns>
    public static KeyCheck ReadKeyCheck(VendorReply reply)
    {
        ArgumentNullException.ThrowIfNull(reply);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(reply.Body);
        }
        catch (JsonException)
        {
            return KeyCheck.Unknown;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return KeyCheck.Unknown;
            }

            return ReadErrorCode(root) switch
            {
                VendorErrorCodes.InvalidApiKey or VendorErrorCodes.ApiKeyExpired => KeyCheck.InvalidKey,
                VendorErrorCodes.TransactionNotFound => KeyCheck.Valid,
                null when reply.IsSuccess => KeyCheck.Valid,
                _ => KeyCheck.Unknown,
            };
        }
    }

    /// <summary>Parses an answer that must be a JSON object.</summary>
    /// <param name="reply">The answer.</param>
    /// <returns>The document; the caller disposes it.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the body is not a JSON object.</exception>
    private static JsonDocument Parse(VendorReply reply)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(reply.Body);
        }
        catch (JsonException)
        {
            throw new FraudLabsProException(reply.IsSuccess ? VendorFault.InvalidReply : VendorFault.ErrorAnswer);
        }

        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            document.Dispose();
            throw new FraudLabsProException(VendorFault.InvalidReply);
        }

        return document;
    }

    /// <summary>Throws when the answer is an error: an error member or a status other than 2xx.</summary>
    /// <param name="reply">The answer.</param>
    /// <param name="root">The parsed body.</param>
    /// <exception cref="FraudLabsProException">Thrown for an error answer.</exception>
    private static void ThrowOnError(VendorReply reply, JsonElement root)
    {
        if (root.TryGetProperty(ErrorMember, out _) || !reply.IsSuccess)
        {
            throw new FraudLabsProException(VendorFault.ErrorAnswer, ReadErrorCode(root));
        }
    }

    /// <summary>Reads a transaction id of safe characters.</summary>
    /// <param name="root">The parsed body.</param>
    /// <returns>The id.</returns>
    /// <exception cref="FraudLabsProException">Thrown when the id is missing or invalid.</exception>
    private static string ReadTransactionId(JsonElement root)
    {
        if (!root.TryGetProperty(IdMember, out var element) || element.ValueKind != JsonValueKind.String)
        {
            throw new FraudLabsProException(VendorFault.InvalidReply);
        }

        var id = element.GetString();
        if (string.IsNullOrEmpty(id)
            || id.Length > MaxTransactionIdLength
            || !id.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_'))
        {
            throw new FraudLabsProException(VendorFault.InvalidReply);
        }

        return id;
    }

    /// <summary>Reads the vendor error code from an <c>error</c> object, as a number or a numeric text.</summary>
    /// <param name="root">The parsed body.</param>
    /// <returns>The code, or <see langword="null"/> when there is none.</returns>
    private static int? ReadErrorCode(JsonElement root)
    {
        if (!root.TryGetProperty(ErrorMember, out var error)
            || error.ValueKind != JsonValueKind.Object
            || !error.TryGetProperty(ErrorCodeMember, out var code))
        {
            return null;
        }

        if (code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var number))
        {
            return number;
        }

        if (code.ValueKind == JsonValueKind.String
            && int.TryParse(code.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return null;
    }
}
