using FinChart.Modules.OrderBook.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinChart.Api.Controllers;

/// <summary>
/// Controller for order book data and heatmaps
/// </summary>
[ApiController]
[Route("api/orderbook")]
public class OrderBookController : ControllerBase
{
    private readonly IHeatmapService _heatmapService;
    private readonly ILogger<OrderBookController> _logger;

    public OrderBookController(
        IHeatmapService heatmapService,
        ILogger<OrderBookController> logger)
    {
        _heatmapService = heatmapService;
        _logger = logger;
    }

    /// <summary>
    /// Gets the current order book for a symbol and exchange
    /// </summary>
    /// <param name="symbol">Trading symbol (e.g., BTCUSDT)</param>
    /// <param name="exchange">Exchange name (e.g., binance, bybit, coinbase)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Current order book with bids and asks</returns>
    [HttpGet("{symbol}/current")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentOrderBook(
        string symbol,
        [FromQuery] string exchange = "coinbase",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var orderBook = await _heatmapService.GetCurrentOrderBookAsync(
                symbol,
                exchange,
                cancellationToken);

            if (orderBook == null)
            {
                return NotFound(new { error = $"No order book data found for {symbol} on {exchange}" });
            }

            return Ok(new
            {
                time = orderBook.Time,
                symbol = orderBook.Symbol,
                exchange = orderBook.Exchange,
                bestBid = orderBook.BestBid,
                bestAsk = orderBook.BestAsk,
                spread = orderBook.Spread,
                midPrice = orderBook.MidPrice,
                bids = orderBook.Bids.OrderByDescending(b => b.Price).Take(20),
                asks = orderBook.Asks.OrderBy(a => a.Price).Take(20)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current order book for {Symbol} {Exchange}", symbol, exchange);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets order book heatmap data for visualization
    /// </summary>
    /// <param name="symbol">Trading symbol</param>
    /// <param name="exchange">Exchange name</param>
    /// <param name="from">Start time (UTC). Default: 1 hour ago</param>
    /// <param name="to">End time (UTC). Default: now</param>
    /// <param name="maxSamples">Maximum number of time samples. Default: 100</param>
    /// <param name="priceLevels">Number of price levels to include. Default: 50</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Heatmap data</returns>
    [HttpGet("{symbol}/heatmap")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHeatmap(
        string symbol,
        [FromQuery] string exchange = "coinbase",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int maxSamples = 100,
        [FromQuery] int priceLevels = 50,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fromTime = from ?? DateTime.UtcNow.AddHours(-1);
            var toTime = to ?? DateTime.UtcNow;

            if (fromTime >= toTime)
            {
                return BadRequest(new { error = "From time must be before To time" });
            }

            if (maxSamples < 1 || maxSamples > 500)
            {
                return BadRequest(new { error = "MaxSamples must be between 1 and 500" });
            }

            if (priceLevels < 1 || priceLevels > 100)
            {
                return BadRequest(new { error = "PriceLevels must be between 1 and 100" });
            }

            var heatmapData = await _heatmapService.GetHeatmapDataAsync(
                symbol,
                exchange,
                fromTime,
                toTime,
                maxSamples,
                priceLevels,
                cancellationToken);

            return Ok(heatmapData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving heatmap data for {Symbol} {Exchange}", symbol, exchange);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }
}
