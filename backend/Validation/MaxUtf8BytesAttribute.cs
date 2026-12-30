using System.ComponentModel.DataAnnotations;
using System.Text;

namespace SeconSbtiBackend.Validation;

/// <summary>
/// Limits the size of a text in UTF-8 bytes. BCrypt only uses the first 72 bytes of a password.
/// Null passes so [Required] decides about missing values.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class MaxUtf8BytesAttribute(int maxBytes) : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null || value is string text && Encoding.UTF8.GetByteCount(text) <= maxBytes;
}