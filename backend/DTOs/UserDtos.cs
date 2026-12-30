using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.DTOs;

public class CreateUserRequest
{
    [Required(ErrorMessage = "Ange ett förnamn.")]
    [StringLength(100, ErrorMessage = "Förnamnet får vara högst 100 tecken.")]
    public string? FirstName { get; init; }

    [Required(ErrorMessage = "Ange ett efternamn.")]
    [StringLength(100, ErrorMessage = "Efternamnet får vara högst 100 tecken.")]
    public string? LastName { get; init; }

    [Required(ErrorMessage = "Ange en e-postadress.")]
    [EmailAddress(ErrorMessage = "Ange en giltig e-postadress.")]
    [StringLength(254, ErrorMessage = "E-postadressen får vara högst 254 tecken.")]
    public string? Email { get; init; }

    [Description("Optional. Left out or null, the user can't log in until a password is set.")]
    [StringLength(72, MinimumLength = 8, ErrorMessage = "Lösenordet måste vara 8–72 tecken.")]
    [MaxUtf8Bytes(72, ErrorMessage = "Lösenordet är för långt.")]
    public string? Password { get; init; }
}

public class UpdateUserRequest
{
    [Required(ErrorMessage = "Ange ett förnamn.")]
    [StringLength(100, ErrorMessage = "Förnamnet får vara högst 100 tecken.")]
    public string? FirstName { get; init; }

    [Required(ErrorMessage = "Ange ett efternamn.")]
    [StringLength(100, ErrorMessage = "Efternamnet får vara högst 100 tecken.")]
    public string? LastName { get; init; }

    [Required(ErrorMessage = "Ange en e-postadress.")]
    [EmailAddress(ErrorMessage = "Ange en giltig e-postadress.")]
    [StringLength(254, ErrorMessage = "E-postadressen får vara högst 254 tecken.")]
    public string? Email { get; init; }
}

public class SetPasswordRequest
{
    [Required(ErrorMessage = "Ange ett lösenord.")]
    [StringLength(72, MinimumLength = 8, ErrorMessage = "Lösenordet måste vara 8–72 tecken.")]
    [MaxUtf8Bytes(72, ErrorMessage = "Lösenordet är för långt.")]
    public string? Password { get; init; }
}
