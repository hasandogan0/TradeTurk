using MediatR;
using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Application.Features.Transactions.Queries;

public class GetMyTransactionsQuery : IRequest<IReadOnlyCollection<TransactionDto>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = TRadeTurk.Application.Common.Paging.DefaultPageSize;

    public Guid UserId { get; set; }
}
