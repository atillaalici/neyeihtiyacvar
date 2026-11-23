using System.Reflection;
using NeyeIhtiyacVar.Api.Endpoints;

namespace NeyeIhtiyacVar.Api.Tests;

public sealed class RegistrationValidationTests
{
    private static Dictionary<string, string[]> Validate(RegisterRequest request) =>
        (Dictionary<string, string[]>)typeof(AuthEndpoints)
            .GetMethod("ValidateRegister", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [request])!;

    [Theory]
    [InlineData("05321234567")]
    [InlineData("+90 532 123 45 67")]
    public void Valid_phone_is_accepted(string phone)
    {
        Assert.Empty(Validate(new("Test Kullanıcı", phone, "test@example.com", "Guvenli123")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123")]
    public void Missing_or_invalid_phone_is_rejected(string? phone)
    {
        var errors = Validate(new("Test Kullanıcı", phone!, "test@example.com", "Guvenli123"));
        Assert.Contains("phoneNumber", errors.Keys);
    }

    [Fact]
    public void Invalid_fields_have_individual_errors()
    {
        var errors = Validate(new("", "123", "invalid", "weak"));
        Assert.Contains("displayName", errors.Keys);
        Assert.Contains("phoneNumber", errors.Keys);
        Assert.Contains("email", errors.Keys);
        Assert.Contains("password", errors.Keys);
    }

    [Theory]
    [InlineData("abcdef")]
    [InlineData("ABCDEF")]
    [InlineData("123456")]
    public void Simple_six_character_passwords_are_accepted(string password)
    {
        Assert.Empty(Validate(new("Test", "05321234567", "test@example.com", password)));
        Assert.Null(ValidateBusinessPassword(password));
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void Password_length_limits_apply_to_both_flows(int length, bool accepted)
    {
        var password = new string('a', length);
        var errors = Validate(new("Test", "05321234567", "test@example.com", password));
        Assert.Equal(!accepted, errors.ContainsKey("password"));
        Assert.Equal(accepted, ValidateBusinessPassword(password) is null);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("      ")]
    public void Empty_passwords_are_rejected(string? password)
    {
        Assert.Contains("password",
            Validate(new("Test", "05321234567", "test@example.com", password!)).Keys);
        Assert.NotNull(ValidateBusinessPassword(password));
    }

    private static string? ValidateBusinessPassword(string? password) =>
        (string?)typeof(BusinessRegistrationEndpoints)
            .GetMethod("ValidatePassword", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [password]);
}
