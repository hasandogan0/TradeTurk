using FluentValidation;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Validation;
using TRadeTurk.Application.Features.Assets.Commands;
using TRadeTurk.Application.Features.Orders.Validators;

namespace TRadeTurk.Application.Features.Assets.Validators;

public class SellAssetCommandValidator : AbstractValidator<SellAssetCommand>
{
    public SellAssetCommandValidator()
    {
        RuleFor(x => x.Symbol).TradableMarketSymbol();

        RuleFor(x => x.Amount)
            .Must(amount => amount == decimal.Truncate(amount)).WithMessage("Hisse senetleri yalnizca tam adet olarak alinip satilabilir.")
            .When(x => TradableSymbols.IsStock(x.Symbol));

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Miktar 0'dan buyuk olmalidir.")
            .LessThanOrEqualTo(CreateOrderCommandValidator.MaxQuantity).WithMessage("Miktar cok buyuk.");

        RuleFor(x => x.RequestedPrice)
            .GreaterThan(0).WithMessage("Fiyat 0'dan buyuk olmalidir.")
            .LessThanOrEqualTo(CreateOrderCommandValidator.MaxPrice).WithMessage("Fiyat cok buyuk.");

        RuleFor(x => x.MaxSlippagePercent!.Value)
            .InclusiveBetween(0m, 10m).WithMessage("Maksimum kayma yuzdesi 0 ile 10 arasinda olmalidir.")
            .When(x => x.MaxSlippagePercent.HasValue);
    }
}
