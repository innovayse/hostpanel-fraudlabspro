using Innovayse.Hostpanel.Plugins.FraudLabsPro.Screening;

namespace Innovayse.Hostpanel.Plugins.FraudLabsPro.Tests.Screening;

/// <summary>The validation of a screen request.</summary>
public sealed class OrderInputValidatorTests
{
    /// <summary>A valid request is normalised: codes upper case, payment mode lower case, empty values absent.</summary>
    [Fact]
    public void Validate_ValidInput_Normalises()
    {
        var input = new OrderScreeningInput
        {
            IpAddress = " 2001:db8::1 ",
            BillCountry = "am",
            Currency = "amd",
            PaymentMode = "CreditCard",
            BillCity = "  ",
        };

        var result = OrderInputValidator.Validate("ORD_1", input);

        result.ErrorCode.Should().BeNull();
        var order = result.Order!;
        order.IpAddress.Should().Be("2001:db8::1");
        order.BillCountry.Should().Be("AM");
        order.Currency.Should().Be("AMD");
        order.PaymentMode.Should().Be("creditcard");
        order.BillCity.Should().BeNull();
    }

    /// <summary>Each invalid field is refused with its own code.</summary>
    /// <param name="orderRef">The order reference.</param>
    /// <param name="field">The field to break.</param>
    /// <param name="value">The invalid value.</param>
    /// <param name="code">The expected code.</param>
    [Theory]
    [InlineData("ORDER-REF-TOO-LONG", "", "", ProblemCodes.OrderRefInvalid)]
    [InlineData("ORD:1", "", "", ProblemCodes.OrderRefInvalid)]
    [InlineData("ORD-1", "ip", "999.1.1.1", ProblemCodes.IpAddressInvalid)]
    [InlineData("ORD-1", "ip", "fe80::1%eth0", ProblemCodes.IpAddressInvalid)]
    [InlineData("ORD-1", "ip", "1", ProblemCodes.IpAddressInvalid)]
    [InlineData("ORD-1", "email", "a@b@c.com", ProblemCodes.EmailInvalid)]
    [InlineData("ORD-1", "country", "USA", ProblemCodes.BillCountryInvalid)]
    [InlineData("ORD-1", "currency", "US", ProblemCodes.CurrencyInvalid)]
    [InlineData("ORD-1", "paymentMode", "cheque", ProblemCodes.PaymentModeInvalid)]
    [InlineData("ORD-1", "bin", "4111111111111111", ProblemCodes.BinNumberInvalid)]
    [InlineData("ORD-1", "bin", "41111a", ProblemCodes.BinNumberInvalid)]
    [InlineData("ORD-1", "address", "line\nbreak", ProblemCodes.BillAddressInvalid)]
    public void Validate_InvalidField_IsRefused(string orderRef, string field, string value, string code)
    {
        var input = new OrderScreeningInput
        {
            IpAddress = field == "ip" ? value : "198.51.100.7",
            Email = field == "email" ? value : null,
            BillCountry = field == "country" ? value : null,
            Currency = field == "currency" ? value : null,
            PaymentMode = field == "paymentMode" ? value : null,
            BinNumber = field == "bin" ? value : null,
            BillAddress = field == "address" ? value : null,
        };

        var result = OrderInputValidator.Validate(orderRef, input);

        result.Order.Should().BeNull();
        result.ErrorCode.Should().Be(code);
    }

    /// <summary>A negative amount is refused.</summary>
    [Fact]
    public void Validate_NegativeAmount_IsRefused()
    {
        var input = new OrderScreeningInput { IpAddress = "198.51.100.7", Amount = -1m };

        OrderInputValidator.Validate("ORD-1", input).ErrorCode.Should().Be(ProblemCodes.AmountInvalid);
    }

    /// <summary>The printed order masks personal data and the card prefix.</summary>
    [Fact]
    public void Order_ToString_MasksPersonalData()
    {
        var input = new OrderScreeningInput
        {
            IpAddress = "198.51.100.7",
            Email = "client@example.com",
            BillAddress = "1 Main Street",
            BinNumber = "411111",
        };

        var printed = OrderInputValidator.Validate("ORD-1", input).Order!.ToString();

        printed.Should().NotContain("198.51.100.7").And.NotContain("client@example.com")
            .And.NotContain("Main Street").And.NotContain("411111");
    }
}
