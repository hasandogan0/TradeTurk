using FluentValidation;
using TRadeTurk.Application.Common.Validation;
using TRadeTurk.Application.Features.Prices.Queries;

namespace TRadeTurk.Application.Features.Prices.Validators;

public class GetLivePriceQueryValidator : AbstractValidator<GetLivePriceQuery>
{
    public GetLivePriceQueryValidator()
    {
        RuleFor(x => x.Symbol).SupportedMarketSymbol();
    }
}
