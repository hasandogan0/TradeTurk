using FluentValidation;
using TRadeTurk.Application.Common.Validation;
using TRadeTurk.Application.Features.Users.Commands;

namespace TRadeTurk.Application.Features.Users.Validators;

public class UpdateCurrentUserCommandValidator : AbstractValidator<UpdateCurrentUserCommand>
{
    private static readonly string[] Themes = ["dark", "light", "system"];

    public UpdateCurrentUserCommandValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.UserName).ValidUserName();

        RuleFor(x => x.PreferredCurrency)
            .NotEmpty().WithMessage("Para birimi bos olamaz.")
            .Matches("^[A-Za-z]{2,12}$").WithMessage("Para birimi 2-12 harften olusmalidir.");

        RuleFor(x => x.ThemePreference)
            .NotEmpty().WithMessage("Tema bos olamaz.")
            .Must(theme => Themes.Contains(theme?.Trim().ToLowerInvariant())).WithMessage("Tema dark, light veya system olmalidir.");
    }
}
