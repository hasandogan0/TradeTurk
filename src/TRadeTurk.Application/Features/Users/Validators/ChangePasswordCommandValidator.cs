using FluentValidation;
using TRadeTurk.Application.Common.Validation;
using TRadeTurk.Application.Features.Users.Commands;

namespace TRadeTurk.Application.Features.Users.Validators;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Mevcut sifre bos olamaz.");
        RuleFor(x => x.NewPassword)
            .StrongPassword()
            .NotEqual(x => x.CurrentPassword).WithMessage("Yeni sifre mevcut sifreyle ayni olamaz.");
    }
}
