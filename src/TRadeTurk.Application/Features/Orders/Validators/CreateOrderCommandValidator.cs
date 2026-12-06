using FluentValidation;
using TRadeTurk.Application.Common.Validation;
using TRadeTurk.Application.Features.Orders.Commands;

namespace TRadeTurk.Application.Features.Orders.Validators;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public const decimal MaxQuantity = 1_000_000_000m;
    public const decimal MaxPrice = 10_000_000m;

    private static readonly string[] Sides = ["BUY", "SELL"];
    private static readonly string[] Types = ["MARKET", "LIMIT", "STOP_LOSS", "TAKE_PROFIT"];

    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.Symbol).SupportedMarketSymbol();

        RuleFor(x => x.Side)
            .Must(side => Sides.Contains(side?.Trim().ToUpperInvariant())).WithMessage("Order side BUY veya SELL olmalidir.");

        RuleFor(x => x.Type)
            .Must(type => Types.Contains(Normalize(type))).WithMessage("Order type MARKET, LIMIT, STOP_LOSS veya TAKE_PROFIT olmalidir.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Miktar 0'dan buyuk olmalidir.")
            .LessThanOrEqualTo(MaxQuantity).WithMessage("Miktar cok buyuk.");

        RuleFor(x => x.Price)
            .NotNull().WithMessage("Limit emir icin fiyat zorunludur.")
            .When(x => Normalize(x.Type) == "LIMIT");

        RuleFor(x => x.Price!.Value)
            .GreaterThan(0).WithMessage("Fiyat 0'dan buyuk olmalidir.")
            .LessThanOrEqualTo(MaxPrice).WithMessage("Fiyat cok buyuk.")
            .When(x => x.Price.HasValue);

        RuleFor(x => x.TriggerPrice)
            .NotNull().WithMessage("Stop-loss / take-profit emri icin tetik fiyati zorunludur.")
            .When(x => Normalize(x.Type) is "STOP_LOSS" or "TAKE_PROFIT");

        RuleFor(x => x.TriggerPrice!.Value)
            .GreaterThan(0).WithMessage("Tetik fiyati 0'dan buyuk olmalidir.")
            .LessThanOrEqualTo(MaxPrice).WithMessage("Tetik fiyati cok buyuk.")
            .When(x => x.TriggerPrice.HasValue);
    }

    private static string Normalize(string? type) => (type ?? string.Empty).Trim().ToUpperInvariant().Replace("-", "_");
}
