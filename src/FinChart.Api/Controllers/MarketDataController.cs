using FinChart.Modules.MarketData.Application.DTOs;
using FinChart.Modules.MarketData.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinChart.Api.Controllers;

/// <summary>
/// API controller for market data operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MarketDataController : ControllerBase
{
    private readonly IMarketDataService _marketDataService;
    private readonly IMarketDataCollectorService _collectorService;
    private readonly ILogger<MarketDataController> _logger;

    public MarketDataController(
        IMarketDataService marketDataService,
        IMarketDataCollectorService collectorService,
        ILogger<MarketDataController> logger)
    {
        _marketDataService = marketDataService;
        _collectorService = collectorService;
        _logger = logger;
    }

    /// <summary>
    /// Gets candles for a specific symbol, exchange, and timeframe
    /// </summary>
    /// <param name="symbol">Trading symbol (e.g., "BTCUSDT")</param>
    /// <param name="exchange">Exchange name (e.g., "binance", "bybit", "coinbase")</param>
    /// <param name="timeframe">Timeframe (e.g., "1m", "5m", "1h", "1d")</param>
    /// <param name="from">Start date (UTC)</param>
    /// <param name="to">End date (UTC)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of candles</returns>
    [HttpGet("candles")]
    [ProducesResponseType(typeof(IEnumerable<CandleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<CandleDto>>> GetCandles(
        [FromQuery] string symbol,
        [FromQuery] string exchange,
        [FromQuery] string timeframe,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest("Symbol is required");

        if (string.IsNullOrWhiteSpace(exchange))
            return BadRequest("Exchange is required");

        if (string.IsNullOrWhiteSpace(timeframe))
            return BadRequest("Timeframe is required");

        if (from >= to)
            return BadRequest("'from' date must be before 'to' date");

        var candles = await _marketDataService.GetCandlesAsync(
            symbol, exchange, timeframe, from, to, cancellationToken);

        return Ok(candles);
    }

    /// <summary>
    /// Gets the latest candle for a specific symbol, exchange, and timeframe
    /// </summary>
    [HttpGet("candles/latest")]
    [ProducesResponseType(typeof(CandleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandleDto>> GetLatestCandle(
        [FromQuery] string symbol,
        [FromQuery] string exchange,
        [FromQuery] string timeframe,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest("Symbol is required");

        if (string.IsNullOrWhiteSpace(exchange))
            return BadRequest("Exchange is required");

        if (string.IsNullOrWhiteSpace(timeframe))
            return BadRequest("Timeframe is required");

        var candle = await _marketDataService.GetLatestCandleAsync(
            symbol, exchange, timeframe, cancellationToken);

        if (candle == null)
            return NotFound();

        return Ok(candle);
    }

    /// <summary>
    /// Gets trades for a specific symbol and exchange
    /// </summary>
    [HttpGet("trades")]
    [ProducesResponseType(typeof(IEnumerable<TradeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<TradeDto>>> GetTrades(
        [FromQuery] string symbol,
        [FromQuery] string exchange,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest("Symbol is required");

        if (string.IsNullOrWhiteSpace(exchange))
            return BadRequest("Exchange is required");

        if (from >= to)
            return BadRequest("'from' date must be before 'to' date");

        var trades = await _marketDataService.GetTradesAsync(
            symbol, exchange, from, to, cancellationToken);

        return Ok(trades);
    }

    /// <summary>
    /// Gets all available symbols across all exchanges
    /// </summary>
    [HttpGet("symbols")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<string>>> GetSymbols(CancellationToken cancellationToken)
    {
        var symbols = await _marketDataService.GetSymbolsAsync(cancellationToken);
        return Ok(symbols);
    }

    /// <summary>
    /// Gets all available symbols for a specific exchange
    /// </summary>
    [HttpGet("symbols/{exchange}")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<string>>> GetSymbolsByExchange(
        string exchange,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(exchange))
            return BadRequest("Exchange is required");

        var symbols = await _marketDataService.GetSymbolsByExchangeAsync(exchange, cancellationToken);
        return Ok(symbols);
    }

    /// <summary>
    /// Subscribes to real-time kline data for a symbol
    /// </summary>
    [HttpPost("subscribe/klines")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubscribeToKlines(
        [FromQuery] string exchange,
        [FromQuery] string symbol,
        [FromQuery] string interval = "1m",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(exchange))
            return BadRequest("Exchange is required");

        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest("Symbol is required");

        await _collectorService.SubscribeToKlinesAsync(exchange, symbol, interval, cancellationToken);
        return Ok(new { message = $"Subscribed to {symbol} klines on {exchange}" });
    }

    /// <summary>
    /// Subscribes to real-time trade data for a symbol
    /// </summary>
    [HttpPost("subscribe/trades")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubscribeToTrades(
        [FromQuery] string exchange,
        [FromQuery] string symbol,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(exchange))
            return BadRequest("Exchange is required");

        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest("Symbol is required");

        await _collectorService.SubscribeToTradesAsync(exchange, symbol, cancellationToken);
        return Ok(new { message = $"Subscribed to {symbol} trades on {exchange}" });
    }

    /// <summary>
    /// Gets connection status for exchanges
    /// </summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(Dictionary<string, bool>), StatusCodes.Status200OK)]
    public ActionResult<Dictionary<string, bool>> GetStatus()
    {
        var status = new Dictionary<string, bool>
        {
            { "binance", _collectorService.IsConnected("binance") },
            { "bybit", _collectorService.IsConnected("bybit") },
            { "coinbase", _collectorService.IsConnected("coinbase") }
        };

        return Ok(status);
    }
}
