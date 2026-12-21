using MediatR;
using Microsoft.AspNetCore.Mvc;
using TRadeTurk.Application.Features.Markets.Queries;

namespace TRadeTurk.WebAPI.Controllers;

[ApiController]
[Route("api/markets")]
public class MarketsController : ControllerBase
{
    private readonly IMediator _mediator;

    public MarketsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("symbols")]
    public async Task<IActionResult> GetSymbols()
    {
        return Ok(await _mediator.Send(new GetMarketSymbolsQuery()));
    }

    [HttpGet("exchanges")]
    public async Task<IActionResult> GetExchanges()
    {
        return Ok(await _mediator.Send(new GetExchangesQuery()));
    }

    [HttpGet("exchanges/{code}/quotes")]
    public async Task<IActionResult> GetExchangeQuotes(string code)
    {
        return Ok(await _mediator.Send(new GetExchangeQuotesQuery(code)));
    }

    [HttpGet("exchanges/{code}/symbols/{symbol}/history")]
    public async Task<IActionResult> GetStockHistory(string code, string symbol, [FromQuery] string range = "1D")
    {
        return Ok(await _mediator.Send(new GetStockHistoryQuery(code, symbol, range)));
    }

    [HttpGet("tickers")]
    public async Task<IActionResult> GetTickers()
    {
        return Ok(await _mediator.Send(new GetMarketTickersQuery()));
    }
}
