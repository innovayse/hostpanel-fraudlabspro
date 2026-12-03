using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using Hostpanel.Sdk.Packaging.Manifest;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Endpoints;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Settings;
using Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Endpoints;

/// <summary><c>plugin.json</c> against the packaging rules the host applies and against the code it points at.</summary>
public sealed class ManifestTests
{
    /// <summary>How the registry reads a manifest.</summary>
    private static readonly JsonSerializerOptions ManifestJson = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>The structural rules of the packaging library hold.</summary>
    [Fact]
    public void Manifest_MeetsThePackagingRules()
    {
        var options = new PluginManifestOptions { ClientPermissionNames = new HashSet<string>(StringComparer.Ordinal) };

        PluginManifestChecker.Validate(ReadManifest(), options).Should().BeNull();
    }

    /// <summary>The id, version and settings match the code.</summary>
    [Fact]
    public void Manifest_MatchesTheCode()
    {
        var manifest = ReadManifest();
        var project = XDocument.Load(RepositoryFiles.ProjectPath("Innovayse.Hostpanel.Plugins.FraudLabsPro.csproj"));

        manifest.Id.Should().Be(SettingKeys.PluginId);
        manifest.Type.Should().Be(PluginType.App);
        manifest.SdkVersion.Should().Be("1.0");
        manifest.Version.Should().Be(project.Descendants("Version").Single().Value);
        typeof(IPluginEndpoints).IsAssignableFrom(typeof(FraudLabsProPlugin).Assembly.GetType(manifest.EntryPoint)).Should().BeTrue();
        var key = manifest.GetSettings().Single(setting => setting.Key == SettingKeys.ApiKey);
        key.Type.Should().Be(PluginSettingType.Secret);
        key.Required.Should().BeTrue();
    }

    /// <summary>The admin routes declared are the ones the plugin serves, and no client or callback route exists.</summary>
    [Fact]
    public void Manifest_DeclaresTheServedRoutesOnly()
    {
        var manifest = ReadManifest();

        manifest.Api.Admin.Select(route => (route.Method, route.Path)).Should().BeEquivalentTo(new[]
        {
            (PluginRouteMethod.Post, PluginRoutes.Screen),
            (PluginRouteMethod.Get, PluginRoutes.Verdict),
            (PluginRouteMethod.Post, PluginRoutes.Review),
            (PluginRouteMethod.Get, PluginRoutes.Connection),
        });
        manifest.Api.Client.Should().BeEmpty();
        manifest.Api.Callbacks.Should().BeEmpty();
    }

    /// <summary>The changelog has a section for the manifest version, which the registry takes as release notes.</summary>
    [Fact]
    public void Changelog_HasASectionForTheVersion()
    {
        var changelog = File.ReadAllText(RepositoryFiles.Path("CHANGELOG.md"));

        changelog.Should().Contain($"## [{ReadManifest().Version}]");
    }

    /// <summary>Reads the manifest the way the registry does.</summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest ReadManifest()
    {
        var text = RepositoryFiles.ManifestText();
        return JsonSerializer.Deserialize<PluginManifest>(text, ManifestJson) ?? throw new InvalidDataException("plugin.json is empty.");
    }
}
