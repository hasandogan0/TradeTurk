using MediatR;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Application.Features.Markets.Queries;

public class GetExchangesQuery : IRequest<IReadOnlyCollection<ExchangeDto>>
{
}

public class GetExchangesQueryHandler : IRequestHandler<GetExchangesQuery, IReadOnlyCollection<ExchangeDto>>
{
    public Task<IReadOnlyCollection<ExchangeDto>> Handle(GetExchangesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyCollection<ExchangeDto> exchanges = ExchangeCatalog.All.Select(ExchangeCatalog.ToDto).ToArray();
        return Task.FromResult(exchanges);
    }
}
