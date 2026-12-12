using System.ComponentModel.DataAnnotations;

namespace TruckFlow.Services;

/// <summary>
/// Перевіряє email лише тоді, коли поле заповнене. Порожнє необов'язкове
/// поле вважається коректним.
/// </summary>
public sealed class OptionalEmailAddressAttribute : ValidationAttribute
{
    private static readonly EmailAddressAttribute Inner = new();

    public OptionalEmailAddressAttribute()
    {
        ErrorMessage = "Некоректна email-адреса";
    }

    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        if (value is string text && string.IsNullOrWhiteSpace(text)) return true;
        return Inner.IsValid(value);
    }
}
