using FinChart.Modules.Analytics.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinChart.Api.Controllers;

/// <summary>
/// Controller for analytics and spaghetti chart data
/// </summary>
[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly ISpaghettiChartService _spaghettiChartService;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(
        ISpaghettiChartService spaghettiChartService,
        ILogger<AnalyticsController> logger)
    {
        _spaghettiChartService = spaghettiChartService;
        _logger = logger;
    }

    /// <summary>
    /// Gets spaghetti chart data showing returns from an anchor point
    /// </summary>
    /// <param name="anchorPointId">ID of the anchor point</param>
    /// <param name="topN">Number of top cryptocurrencies to include. Default: 200</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Spaghetti chart data with returns for each symbol</returns>
    [HttpGet("spaghetti")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpaghettiChart(
        [FromQuery] Guid? anchorPointId = null,
        [FromQuery] int topN = 200,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (topN < 1 || topN > 500)
            {
                return BadRequest(new { error = "TopN must be between 1 and 500" });
            }

            // If no anchor point specified, use the most recent one
            Guid selectedAnchorPointId;
            if (anchorPointId.HasValue)
            {
                selectedAnchorPointId = anchorPointId.Value;
            }
            else
            {
                var anchorPoints = await _spaghettiChartService.GetAnchorPointsAsync(cancellationToken);
                var latestAnchorPoint = anchorPoints.FirstOrDefault();

                if (latestAnchorPoint == null)
                {
                    return NotFound(new { error = "No anchor points found. Create an anchor point first." });
                }

                selectedAnchorPointId = latestAnchorPoint.Id;
            }

            var chartData = await _spaghettiChartService.GetSpaghettiChartDataAsync(
                selectedAnchorPointId,
                topN,
                cancellationToken);

            return Ok(chartData);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Anchor point not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving spaghetti chart data");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets all anchor points
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of anchor points</returns>
    [HttpGet("anchor-points")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnchorPoints(CancellationToken cancellationToken = default)
    {
        try
        {
            var anchorPoints = await _spaghettiChartService.GetAnchorPointsAsync(cancellationToken);

            return Ok(new
            {
                anchorPoints = anchorPoints.Select(ap => new
                {
                    id = ap.Id,
                    name = ap.Name,
                    anchorTime = ap.AnchorTime,
                    description = ap.Description,
                    createdAt = ap.CreatedAt,
                    updatedAt = ap.UpdatedAt
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving anchor points");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Creates a new anchor point
    /// </summary>
    /// <param name="request">Anchor point creation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created anchor point</returns>
    [HttpPost("anchor-points")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAnchorPoint(
        [FromBody] CreateAnchorPointRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest(new { error = "Name is required" });
            }

            var anchorPoint = await _spaghettiChartService.CreateAnchorPointAsync(
                request.Name,
                request.AnchorTime,
                request.Description,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetAnchorPoints),
                new
                {
                    id = anchorPoint.Id,
                    name = anchorPoint.Name,
                    anchorTime = anchorPoint.AnchorTime,
                    description = anchorPoint.Description,
                    createdAt = anchorPoint.CreatedAt
                });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid anchor point data");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating anchor point");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Updates an existing anchor point
    /// </summary>
    /// <param name="id">Anchor point ID</param>
    /// <param name="request">Update request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated anchor point</returns>
    [HttpPut("anchor-points/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAnchorPoint(
        Guid id,
        [FromBody] UpdateAnchorPointRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest(new { error = "Name is required" });
            }

            var anchorPoint = await _spaghettiChartService.UpdateAnchorPointAsync(
                id,
                request.Name,
                request.AnchorTime,
                request.Description,
                cancellationToken);

            return Ok(new
            {
                id = anchorPoint.Id,
                name = anchorPoint.Name,
                anchorTime = anchorPoint.AnchorTime,
                description = anchorPoint.Description,
                updatedAt = anchorPoint.UpdatedAt
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Anchor point not found: {Id}", id);
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid anchor point data");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating anchor point {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Deletes an anchor point
    /// </summary>
    /// <param name="id">Anchor point ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content</returns>
    [HttpDelete("anchor-points/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAnchorPoint(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _spaghettiChartService.DeleteAnchorPointAsync(id, cancellationToken);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting anchor point {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Internal server error" });
        }
    }
}

/// <summary>
/// Request for creating an anchor point
/// </summary>
public record CreateAnchorPointRequest
{
    public string Name { get; init; } = string.Empty;
    public DateTime AnchorTime { get; init; }
    public string? Description { get; init; }
}

/// <summary>
/// Request for updating an anchor point
/// </summary>
public record UpdateAnchorPointRequest
{
    public string Name { get; init; } = string.Empty;
    public DateTime AnchorTime { get; init; }
    public string? Description { get; init; }
}
