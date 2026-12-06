using MediatR;
using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Application.Features.Orders.Queries;

public class GetOrderHistoryQuery : IRequest<IReadOnlyCollection<OrderDto>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = TRadeTurk.Application.Common.Paging.DefaultPageSize;

}
