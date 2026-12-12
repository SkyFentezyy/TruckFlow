using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace TruckFlow.Services;

/// <summary>
/// Локалізує стандартні повідомлення валідації та прибирає обов'язковість
/// для логічних полів (прапорець «активний» не повинен вимагати позначки).
/// </summary>
public sealed class UkrainianValidationMetadataProvider : IValidationMetadataProvider
{
    private const string RequiredMessage = "Заповніть поле «{0}»";
    private const string MaxLengthMessage = "Поле «{0}» не може бути довшим за {1} символів.";
    private const string MinLengthMessage = "Поле «{0}» має містити щонайменше {1} символів.";
    private const string StringLengthMessage = "Поле «{0}» має містити не більше {1} символів.";
    private const string RangeMessage = "Поле «{0}» має бути в межах від {1} до {2}.";
    private const string RegexMessage = "Поле «{0}» має некоректний формат.";
    private const string EmailMessage = "Некоректна email-адреса.";
    private const string CompareMessage = "Значення полів не збігаються.";
    private const string PhoneMessage = "Некоректний номер телефону.";
    private const string UrlMessage = "Некоректна адреса сайту.";

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        var validators = context.ValidationMetadata.ValidatorMetadata;

        if (context.Key.ModelType == typeof(bool) || context.Key.ModelType == typeof(bool?))
        {
            context.ValidationMetadata.IsRequired = false;
            for (var i = validators.Count - 1; i >= 0; i--)
                if (validators[i] is RequiredAttribute)
                    validators.RemoveAt(i);
            return;
        }

        for (var i = 0; i < validators.Count; i++)
        {
            switch (validators[i])
            {
                case RequiredAttribute required:
                    if (NeedsLocalization(required.ErrorMessage))
                        required.ErrorMessage = RequiredMessage;
                    break;

                case MaxLengthAttribute max:
                    if (NeedsLocalization(max.ErrorMessage))
                        max.ErrorMessage = MaxLengthMessage;
                    break;

                case MinLengthAttribute min:
                    if (NeedsLocalization(min.ErrorMessage))
                        min.ErrorMessage = MinLengthMessage;
                    break;

                case StringLengthAttribute text:
                    if (NeedsLocalization(text.ErrorMessage))
                        text.ErrorMessage = StringLengthMessage;
                    break;

                case RangeAttribute range:
                    if (NeedsLocalization(range.ErrorMessage))
                        range.ErrorMessage = RangeMessage;
                    break;

                case RegularExpressionAttribute regex:
                    if (NeedsLocalization(regex.ErrorMessage))
                        regex.ErrorMessage = RegexMessage;
                    break;

                case EmailAddressAttribute email:
                    if (NeedsLocalization(email.ErrorMessage))
                        email.ErrorMessage = EmailMessage;
                    break;

                case CompareAttribute compare:
                    if (NeedsLocalization(compare.ErrorMessage))
                        compare.ErrorMessage = CompareMessage;
                    break;

                case PhoneAttribute phone:
                    if (NeedsLocalization(phone.ErrorMessage))
                        phone.ErrorMessage = PhoneMessage;
                    break;

                case UrlAttribute url:
                    if (NeedsLocalization(url.ErrorMessage))
                        url.ErrorMessage = UrlMessage;
                    break;
            }
        }
    }

    private static bool NeedsLocalization(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return true;
        if (message.Contains("Поле «", StringComparison.Ordinal)) return false;
        if (message.Contains("Заповніть", StringComparison.Ordinal)) return false;
        if (message.Contains("Некоректн", StringComparison.Ordinal)) return false;
        if (message.Contains("символ", StringComparison.Ordinal)) return false;
        if (message.Contains("збігаються", StringComparison.Ordinal)) return false;

        return message.StartsWith("The ", StringComparison.Ordinal)
               || message.Contains("field is required", StringComparison.Ordinal)
               || message.Contains("must be", StringComparison.Ordinal);
    }
}
