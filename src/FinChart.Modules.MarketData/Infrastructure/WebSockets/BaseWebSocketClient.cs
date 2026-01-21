using Microsoft.Extensions.Logging;
using System.Net.WebSockets;
using System.Text;

namespace FinChart.Modules.MarketData.Infrastructure.WebSockets;

/// <summary>
/// Base WebSocket client with reconnection logic and error handling
/// </summary>
public abstract class BaseWebSocketClient : IDisposable
{
    private readonly ILogger _logger;
    private readonly string _exchangeName;
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _receiveTask;

    private const int MaxReconnectAttempts = 10;
    private const int InitialReconnectDelayMs = 1000;
    private const int MaxReconnectDelayMs = 60000;

    protected BaseWebSocketClient(ILogger logger, string exchangeName)
    {
        _logger = logger;
        _exchangeName = exchangeName;
    }

    /// <summary>
    /// Gets the WebSocket endpoint URI
    /// </summary>
    protected abstract string GetWebSocketUri();

    /// <summary>
    /// Handles received messages
    /// </summary>
    protected abstract Task OnMessageReceivedAsync(string message, CancellationToken cancellationToken);

    /// <summary>
    /// Called when connection is established
    /// </summary>
    protected virtual Task OnConnectedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Called when connection is lost
    /// </summary>
    protected virtual Task OnDisconnectedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Connects to the WebSocket server
    /// </summary>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (_webSocket?.State == WebSocketState.Open)
        {
            _logger.LogWarning("{Exchange} WebSocket is already connected", _exchangeName);
            return;
        }

        _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var uri = GetWebSocketUri();

        _logger.LogInformation("Connecting to {Exchange} WebSocket: {Uri}", _exchangeName, uri);

        await ConnectWithRetryAsync(uri, _cancellationTokenSource.Token);

        // Start receiving messages
        _receiveTask = Task.Run(() => ReceiveLoopAsync(_cancellationTokenSource.Token), _cancellationTokenSource.Token);
    }

    private async Task ConnectWithRetryAsync(string uri, CancellationToken cancellationToken)
    {
        var attempt = 0;
        var delay = InitialReconnectDelayMs;

        while (attempt < MaxReconnectAttempts && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                _webSocket?.Dispose();
                _webSocket = new ClientWebSocket();

                await _webSocket.ConnectAsync(new Uri(uri), cancellationToken);

                _logger.LogInformation("{Exchange} WebSocket connected successfully", _exchangeName);

                await OnConnectedAsync(cancellationToken);
                return;
            }
            catch (Exception ex)
            {
                attempt++;
                _logger.LogError(ex, "{Exchange} WebSocket connection attempt {Attempt} failed", _exchangeName, attempt);

                if (attempt >= MaxReconnectAttempts)
                {
                    _logger.LogError("{Exchange} WebSocket max reconnection attempts reached", _exchangeName);
                    throw;
                }

                _logger.LogInformation("{Exchange} WebSocket retrying in {Delay}ms", _exchangeName, delay);
                await Task.Delay(delay, cancellationToken);

                // Exponential backoff
                delay = Math.Min(delay * 2, MaxReconnectDelayMs);
            }
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[1024 * 4];

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (_webSocket == null || _webSocket.State != WebSocketState.Open)
                {
                    _logger.LogWarning("{Exchange} WebSocket disconnected, attempting reconnect", _exchangeName);
                    await OnDisconnectedAsync(cancellationToken);
                    await ConnectWithRetryAsync(GetWebSocketUri(), cancellationToken);
                    continue;
                }

                var messageBuilder = new StringBuilder();
                WebSocketReceiveResult result;

                do
                {
                    result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _logger.LogInformation("{Exchange} WebSocket received close message", _exchangeName);
                        await OnDisconnectedAsync(cancellationToken);
                        await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", cancellationToken);
                        return;
                    }

                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    messageBuilder.Append(message);

                } while (!result.EndOfMessage);

                var completeMessage = messageBuilder.ToString();

                if (!string.IsNullOrEmpty(completeMessage))
                {
                    await OnMessageReceivedAsync(completeMessage, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("{Exchange} WebSocket receive loop cancelled", _exchangeName);
                break;
            }
            catch (WebSocketException ex)
            {
                _logger.LogError(ex, "{Exchange} WebSocket error occurred", _exchangeName);
                await OnDisconnectedAsync(cancellationToken);

                // Attempt to reconnect
                if (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(InitialReconnectDelayMs, cancellationToken);
                    await ConnectWithRetryAsync(GetWebSocketUri(), cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Exchange} WebSocket unexpected error", _exchangeName);
            }
        }
    }

    /// <summary>
    /// Sends a message through the WebSocket
    /// </summary>
    protected async Task SendMessageAsync(string message, CancellationToken cancellationToken = default)
    {
        if (_webSocket == null || _webSocket.State != WebSocketState.Open)
        {
            throw new InvalidOperationException($"{_exchangeName} WebSocket is not connected");
        }

        var bytes = Encoding.UTF8.GetBytes(message);
        await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);

        _logger.LogDebug("{Exchange} WebSocket sent message: {Message}", _exchangeName, message);
    }

    /// <summary>
    /// Disconnects from the WebSocket server
    /// </summary>
    public async Task DisconnectAsync()
    {
        _logger.LogInformation("Disconnecting {Exchange} WebSocket", _exchangeName);

        _cancellationTokenSource?.Cancel();

        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
        {
            try
            {
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnecting", CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Exchange} WebSocket error during disconnect", _exchangeName);
            }
        }

        if (_receiveTask != null)
        {
            try
            {
                await _receiveTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Exchange} WebSocket error waiting for receive task", _exchangeName);
            }
        }

        _logger.LogInformation("{Exchange} WebSocket disconnected", _exchangeName);
    }

    /// <summary>
    /// Gets the current connection state
    /// </summary>
    public bool IsConnected => _webSocket?.State == WebSocketState.Open;

    public void Dispose()
    {
        DisconnectAsync().GetAwaiter().GetResult();
        _webSocket?.Dispose();
        _cancellationTokenSource?.Dispose();
    }
}
