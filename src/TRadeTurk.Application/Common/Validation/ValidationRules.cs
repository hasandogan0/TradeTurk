using FluentValidation;

namespace TRadeTurk.Application.Common.Validation;

public static class ValidationRules
{
    public const int MaxPasswordLength = 128;

    /// <summary>Shared password policy: 8-128 chars, at least one upper case, lower case letter and digit.</summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Sifre bos olamaz.")
            .MinimumLength(8).WithMessage("Sifre en az 8 karakter olmalidir.")
            .MaximumLength(MaxPasswordLength).WithMessage($"Sifre en fazla {MaxPasswordLength} karakter olabilir.")
            .Matches("[A-Z]").WithMessage("Sifre en az bir buyuk harf icermelidir.")
            .Matches("[a-z]").WithMessage("Sifre en az bir kucuk harf icermelidir.")
            .Matches("[0-9]").WithMessage("Sifre en az bir rakam icermelidir.");
    }

    public static IRuleBuilderOptions<T, string> SupportedMarketSymbol<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Sembol bos olamaz.")
            .Must(symbol => MarketSymbols.IsSupported(symbol ?? string.Empty)).WithMessage("Desteklenmeyen market sembolu.");
    }

    public static IRuleBuilderOptions<T, string> TradableMarketSymbol<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Sembol bos olamaz.")
            .Must(symbol => TradableSymbols.IsTradable(symbol)).WithMessage("Desteklenmeyen market sembolu.");
    }

    public static IRuleBuilderOptions<T, string> ValidFullName<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Ad soyad bos olamaz.")
            .MinimumLength(2).WithMessage("Ad soyad en az 2 karakter olmalidir.")
            .MaximumLength(120).WithMessage("Ad soyad en fazla 120 karakter olabilir.");
    }

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Email bos olamaz.")
            .MaximumLength(160).WithMessage("Email en fazla 160 karakter olabilir.")
            .EmailAddress().WithMessage("Gecerli bir email girin.");
    }

    public static IRuleBuilderOptions<T, string> ValidUserName<T>(this IRuleBuilder<T, string> rule)
    {
        return rule
            .NotEmpty().WithMessage("Kullanici adi bos olamaz.")
            .MinimumLength(3).WithMessage("Kullanici adi en az 3 karakter olmalidir.")
            .MaximumLength(80).WithMessage("Kullanici adi en fazla 80 karakter olabilir.")
            .Matches("^[A-Za-z0-9._-]+$").WithMessage("Kullanici adi yalnizca harf, rakam, nokta, alt cizgi ve tire icerebilir.");
    }
}
