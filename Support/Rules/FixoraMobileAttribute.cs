using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Fixora.Support.Rules;

public class FixoraMobileAttribute : ValidationAttribute
{
    public const string Message = "Enter a Saudi mobile number: 9 digits starting with 50, 53, 54, 55, 56, 57, 58 or 59.";

    public static bool Passes(string? value)
    {
        return Regex.IsMatch(value ?? "", @"^05[034-9]-\d{3}-\d{4}$");
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || (value is string s && s == ""))
        {
            return ValidationResult.Success;
        }

        return Passes(value.ToString()) ? ValidationResult.Success : new ValidationResult(Message);
    }
}
