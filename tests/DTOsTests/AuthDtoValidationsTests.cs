using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using SeconSbtiBackend.DTOs;
 
namespace tests.DTOsTests;
 
public class AuthDtoValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
 
    /*********************LoginRequestDTO**********************/
 
    [Fact]
    public void Login_ValidRequest_HasNoErrors()
    {
        var dto = new LoginRequestDTO { Email = "anna@secon.se", Password = "password123" };
        Validate(dto).Should().BeEmpty();
    }
 
    [Fact]
    public void Login_MissingFields_AreInvalid()
    {
        var dto = new LoginRequestDTO();
        Validate(dto).SelectMany(r => r.MemberNames).Should()
            .Contain(new[] { nameof(LoginRequestDTO.Email), nameof(LoginRequestDTO.Password) });
    }
 
    [Fact]
    public void Login_InvalidEmail_IsInvalid()
    {
        var dto = new LoginRequestDTO { Email = "not-email", Password = "x" };
        Validate(dto).SelectMany(r => r.MemberNames).Should().Contain(nameof(LoginRequestDTO.Email));
    }
}