using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using SeconSbtiBackend.DTOs;

namespace tests.DTOsTests;

public class UserDtosTests
{
    [Fact]
    public void CreateUser_ValidWithoutPassword_Passes()
    {
        Validate(ValidCreate(password: null)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(8)]
    [InlineData(72)]
    public void CreateUser_ValidWithPasswordAtLengthBounds_Passes(int length)
    {
        Validate(ValidCreate(password: new string('x', length))).Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateUser_MissingFirstName_Fails(string? firstName)
    {
        var results = Validate(ValidCreate(firstName: firstName));
        AssertSingleError(results, nameof(CreateUserRequest.FirstName), "Ange ett förnamn.");
    }

    [Fact]
    public void CreateUser_TooLongFirstName_Fails()
    {
        var results = Validate(ValidCreate(firstName: new string('a', 101)));
        AssertSingleError(results, nameof(CreateUserRequest.FirstName), "Förnamnet får vara högst 100 tecken.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateUser_MissingLastName_Fails(string? lastName)
    {
        var results = Validate(ValidCreate(lastName: lastName));
        AssertSingleError(results, nameof(CreateUserRequest.LastName), "Ange ett efternamn.");
    }

    [Fact]
    public void CreateUser_TooLongLastName_Fails()
    {
        var results = Validate(ValidCreate(lastName: new string('a', 101)));
        AssertSingleError(results, nameof(CreateUserRequest.LastName), "Efternamnet får vara högst 100 tecken.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CreateUser_MissingEmail_Fails(string? email)
    {
        var results = Validate(ValidCreate(email: email));
        AssertSingleError(results, nameof(CreateUserRequest.Email), "Ange en e-postadress.");
    }

    [Theory]
    [InlineData("inte-en-epost")]
    [InlineData("@secon.se")]
    [InlineData("anna@")]
    public void CreateUser_InvalidEmail_Fails(string email)
    {
        var results = Validate(ValidCreate(email: email));
        AssertSingleError(results, nameof(CreateUserRequest.Email), "Ange en giltig e-postadress.");
    }

    [Fact]
    public void CreateUser_EmailAtAndAboveMaxLength_MatchesLimit()
    {
        Validate(ValidCreate(email: $"{new string('a', 245)}@secon.se")).Should().BeEmpty();
        var tooLong = Validate(ValidCreate(email: $"{new string('a', 246)}@secon.se"));
        AssertSingleError(tooLong, nameof(CreateUserRequest.Email), "E-postadressen får vara högst 254 tecken.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData(73)]
    public void CreateUser_InvalidPasswordLength_Fails(object input)
    {
        var password = input is int len ? new string('x', len) : (string)input;
        var results = Validate(ValidCreate(password: password));
        AssertHasError(results, nameof(CreateUserRequest.Password), "Lösenordet måste vara 8–72 tecken.");
    }

    [Fact]
    public void UpdateUser_ValidAtMaxLengths_Passes()
    {
        var dto = ValidUpdate(
            firstName: new string('a', 100),
            lastName: new string('b', 100),
            email: $"{new string('c', 245)}@secon.se");

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateUser_MissingFirstName_Fails(string? firstName)
    {
        var results = Validate(ValidUpdate(firstName: firstName));
        AssertSingleError(results, nameof(UpdateUserRequest.FirstName), "Ange ett förnamn.");
    }

    [Fact]
    public void UpdateUser_TooLongFirstName_Fails()
    {
        var results = Validate(ValidUpdate(firstName: new string('a', 101)));
        AssertSingleError(results, nameof(UpdateUserRequest.FirstName), "Förnamnet får vara högst 100 tecken.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateUser_MissingLastName_Fails(string? lastName)
    {
        var results = Validate(ValidUpdate(lastName: lastName));
        AssertSingleError(results, nameof(UpdateUserRequest.LastName), "Ange ett efternamn.");
    }

    [Fact]
    public void UpdateUser_TooLongLastName_Fails()
    {
        var results = Validate(ValidUpdate(lastName: new string('a', 101)));
        AssertSingleError(results, nameof(UpdateUserRequest.LastName), "Efternamnet får vara högst 100 tecken.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void UpdateUser_MissingEmail_Fails(string? email)
    {
        var results = Validate(ValidUpdate(email: email));
        AssertSingleError(results, nameof(UpdateUserRequest.Email), "Ange en e-postadress.");
    }

    [Fact]
    public void UpdateUser_InvalidEmail_Fails()
    {
        var results = Validate(ValidUpdate(email: "inte-en-epost"));
        AssertSingleError(results, nameof(UpdateUserRequest.Email), "Ange en giltig e-postadress.");
    }

    [Fact]
    public void UpdateUser_TooLongEmail_Fails()
    {
        var results = Validate(ValidUpdate(email: $"{new string('a', 246)}@secon.se"));
        AssertSingleError(results, nameof(UpdateUserRequest.Email), "E-postadressen får vara högst 254 tecken.");
    }

    [Theory]
    [InlineData(8)]
    [InlineData(72)]
    public void SetPassword_ValidAtLengthBounds_Passes(int length)
    {
        Validate(new SetPasswordRequest { Password = new string('x', length) }).Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetPassword_MissingPassword_Fails(string? password)
    {
        var results = Validate(new SetPasswordRequest { Password = password });
        AssertHasError(results, nameof(SetPasswordRequest.Password), "Ange ett lösenord.");
    }

    [Theory]
    [InlineData(7)]
    [InlineData(73)]
    public void SetPassword_OutOfRangePassword_Fails(int length)
    {
        var results = Validate(new SetPasswordRequest { Password = new string('x', length) });
        AssertHasError(results, nameof(SetPasswordRequest.Password), expectedMessage: length == 7 ? "Lösenordet måste vara 8–72 tecken." : "Lösenordet är för långt.");
    }

    private static CreateUserRequest ValidCreate(
        string? firstName = "Anna",
        string? lastName = "Berg",
        string? email = "anna@secon.se",
        string? password = "Password1!") =>
        new()
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Password = password
        };

    private static UpdateUserRequest ValidUpdate(
        string? firstName = "Anna",
        string? lastName = "Berg",
        string? email = "anna@secon.se") =>
        new()
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email
        };

    private static List<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }

    private static void AssertSingleError(
        List<ValidationResult> results,
        string memberName,
        string expectedMessage)
    {
        results.Should().ContainSingle();
        results[0].MemberNames.Should().Contain(memberName);
        results[0].ErrorMessage.Should().Be(expectedMessage);
    }

    private static void AssertHasError(
        List<ValidationResult> results,
        string memberName,
        string expectedMessage)
    {
        results.Should().Contain(result =>
            result.MemberNames.Contains(memberName) &&
            result.ErrorMessage == expectedMessage);
    }
}