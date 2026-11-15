using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Fixora.Support.Rules;

public class NotContainFirstNameOrPhoneAttribute : ValidationAttribute
{
    public const string Message = "Don't use your name or phone number in the password.";

    private readonly string? _firstNameProperty;
    private readonly string? _phoneProperty;

    public NotContainFirstNameOrPhoneAttribute(string? firstNameProperty = null, string? phoneProperty = null)
    {
        _firstNameProperty = firstNameProperty;
        _phoneProperty = phoneProperty;
    }

    public static bool Passes(string? value, string? firstName, string? phone)
    {
        var v = (value ?? "").ToLowerInvariant();
        var name = (firstName ?? "").Trim().ToLowerInvariant();
        var digits = Phone.Digits(phone);
        var containsName = name.Length >= 3 && v.Contains(name);
        var containsPhone = digits.Length == 9 && Regex.Replace(v, @"\D", "").Contains(digits);

        return !(containsName || containsPhone);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || (value is string s && s == ""))
        {
            return ValidationResult.Success;
        }
        var type = validationContext.ObjectType;
        var first = _firstNameProperty != null ? type.GetProperty(_firstNameProperty)?.GetValue(validationContext.ObjectInstance) as string : null;
        var phone = _phoneProperty != null ? type.GetProperty(_phoneProperty)?.GetValue(validationContext.ObjectInstance) as string : null;

        return Passes(value.ToString(), first, phone) ? ValidationResult.Success : new ValidationResult(Message);
    }
}
