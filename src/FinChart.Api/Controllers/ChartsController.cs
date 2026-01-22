using FinChart.Modules.Charts.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinChart.Api.Controllers;

/// <summary>
/// Controller for chart data and timeframe aggregation
/// </summary>
[ApiController]
[Route("api/charts")]
public class ChartsController : ControllerBase
{
    private readonly IChartDataService _chartDataService;
    private readonly ILogger<ChartsController> _logger;

    public ChartsController(
        IChartDataService chartDataService,
        ILogger<ChartsController> logger)
    {
        _chartDataService = chartDataService;
        _logger = logger;
    }

    /// <summary>
    /// Gets candles for a specific symbol and exchange with optional timeframe aggregation
    /// </summary>
    /// <param name="symbol">Trading symbol (e.g., BTCUSDT)</param>
    /// <param name="exchange">Exchange name (e.g., binance, bybit, coinbase)</param>
    /// <param name="timeframe">Timeframe for aggregation (1m, 5m, 15m, 1h, 4h, 1d). Default: 1m</param>
    /// <param name="from">Start time (UTC). Default: 24 hours ago</param>
    /// <param name="to">End time (UTC). Default: now</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Array of candles</returns>
    [HttpGet("{symbol}/candles")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCandles(
        string symbol,
        [FromQuery] string exchange = "coinbase",
        [FromQuery] string timeframe = "1m",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fromTime = from ?? DateTime.UtcNow.AddDays(-1);
            var toTime = to ?? DateTime.UtcNow;

            if (fromTime >= toTime)
            {
                return BadRequest(new { error = "From time must be before To time" });
            }

            var candles = await _chartDataService.GetCandlesAsync(
                symbol,
                exchange,
                timeframe,
                fromTime,
                toTime,
                cancellationToken);

            var result = candles.Select(c => new
            {
                time = c.Time,
                symbol = c.Symbol,
                exchange = c.Exchange,
                timeframe = c.Timeframe,
                open = c.Open,
                high = c.High,
                low = c.Low,
                close = c.Close,
                volume = c.Volume,
                quoteVolume = c.QuoteVolume,
                numberOfTrades = c.NumberOfTrades
            });

            return Ok(new
            {
                symbol,
                exchange,
                timeframe,
                from = fromTime,
                to = toTime,
                count = result.Count(),
                candles = result
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for candles");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving candles for {Symbol} {Exchange} {Timeframe}", symbol, exchange, timeframe);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets the latest candle for a symbol
    /// </summary>
    /// <param name="symbol">Trading symbol</param>
    /// <param name="exchange">Exchange name</param>
    /// <param name="timeframe">Timeframe (1m, 5m, 15m, 1h, 4h, 1d). Default: 1m</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Latest candle or null</returns>
    [HttpGet("{symbol}/latest")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetLatestCandle(
        string symbol,
        [FromQuery] string exchange = "coinbase",
        [FromQuery] string timeframe = "1m",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var candle = await _chartDataService.GetLatestCandleAsync(
                symbol,
                exchange,
                timeframe,
                cancellationToken);

            if (candle == null)
            {
                return NotFound(new { error = $"No candles found for {symbol} on {exchange}" });
            }

            return Ok(new
            {
                time = candle.Time,
                symbol = candle.Symbol,
                exchange = candle.Exchange,
                timeframe = candle.Timeframe,
                open = candle.Open,
                high = candle.High,
                low = candle.Low,
                close = candle.Close,
                volume = candle.Volume,
                quoteVolume = candle.QuoteVolume,
                numberOfTrades = candle.NumberOfTrades
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for latest candle");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving latest candle for {Symbol} {Exchange} {Timeframe}", symbol, exchange, timeframe);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets available symbols across all exchanges
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of symbols</returns>
    [HttpGet("symbols")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSymbols(CancellationToken cancellationToken = default)
    {
        try
        {
            var symbols = await _chartDataService.GetAvailableSymbolsAsync(cancellationToken);
            return Ok(new { symbols = symbols.OrderBy(s => s) });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving symbols");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets available symbols for a specific exchange
    /// </summary>
    /// <param name="exchange">Exchange name</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of symbols</returns>
    [HttpGet("exchanges/{exchange}/symbols")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSymbolsByExchange(
        string exchange,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var symbols = await _chartDataService.GetAvailableSymbolsByExchangeAsync(exchange, cancellationToken);
            return Ok(new { exchange, symbols = symbols.OrderBy(s => s) });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving symbols for exchange {Exchange}", exchange);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets supported timeframes
    /// </summary>
    /// <returns>List of supported timeframes</returns>
    [HttpGet("timeframes")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetTimeframes()
    {
        var timeframes = _chartDataService.GetSupportedTimeframes();
        return Ok(new { timeframes });
    }
}
