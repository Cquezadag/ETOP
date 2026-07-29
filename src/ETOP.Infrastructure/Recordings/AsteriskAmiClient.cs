using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ETOP.Infrastructure.Recordings;

public interface IAsteriskAmiClient : IDisposable
{
    Task<bool> ConnectAsync(CancellationToken ct = default);
    Task DisconnectAsync();
    bool IsConnected { get; }
    Task<string> SendActionAsync(string action, Dictionary<string, string> parameters, CancellationToken ct = default);
    Task<bool> MonitorChannelAsync(string channel, string filename, CancellationToken ct = default);
    Task<bool> StopMonitorAsync(string channel, CancellationToken ct = default);
    Task<Dictionary<string, string>?> GetChannelVariableAsync(string channel, string variable, CancellationToken ct = default);
    Task<List<Dictionary<string, string>>> GetChannelsAsync(CancellationToken ct = default);
    event Action<AsteriskEvent>? OnEvent;
}

public class AsteriskEvent
{
    public string Event { get; set; } = string.Empty;
    public Dictionary<string, string> Headers { get; set; } = new();
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}

public class AsteriskAmiClient : IAsteriskAmiClient
{
    private readonly AsteriskAmiConfig _config;
    private readonly ILogger<AsteriskAmiClient> _logger;
    private TcpClient? _tcpClient;
    private NetworkStream? _stream;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<Dictionary<string, string>>> _pendingActions = new();
    private string _lastEventUniqueId = string.Empty;

    public bool IsConnected => _tcpClient?.Connected ?? false;

    public event Action<AsteriskEvent>? OnEvent;

    public AsteriskAmiClient(IOptions<AsteriskAmiConfig> config, ILogger<AsteriskAmiClient> logger)
    {
        _config = config.Value;
        _logger = logger;
    }

    public async Task<bool> ConnectAsync(CancellationToken ct = default)
    {
        try
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(_config.Host, _config.Port, ct);
            _stream = _tcpClient.GetStream();
            _reader = new StreamReader(_stream, Encoding.ASCII);
            _writer = new StreamWriter(_stream, Encoding.ASCII) { AutoFlush = true };

            var banner = await _reader.ReadLineAsync(ct);
            _logger.LogInformation("AMI Banner: {Banner}", banner);

            if (!banner?.Contains("Asterisk") == true)
            {
                _logger.LogWarning("Unexpected AMI banner: {Banner}", banner);
            }

            // Start listen loop BEFORE login so responses are captured
            _cts = new CancellationTokenSource();
            _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token), _cts.Token);
            await Task.Delay(200, ct);

            var loginResult = await SendActionAsync("Login", new Dictionary<string, string>
            {
                ["Username"] = _config.Username,
                ["Secret"] = _config.Password,
                ["Events"] = "on"
            }, ct);

            _logger.LogInformation("AMI Login: {Result}", loginResult);

            if (loginResult != "Success")
            {
                _cts?.Cancel();
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Asterisk AMI at {Host}:{Port}", _config.Host, _config.Port);
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        try
        {
            _cts?.Cancel();
            if (_listenTask != null)
                await Task.WhenAny(_listenTask, Task.Delay(2000));

            if (_writer != null) await _writer.WriteLineAsync("Logoff");
            _reader?.Dispose();
            _writer?.Dispose();
            _stream?.Dispose();
            _tcpClient?.Dispose();
            _logger.LogInformation("AMI Disconnected");
        }
        catch { }
    }

    public async Task<string> SendActionAsync(string action, Dictionary<string, string> parameters, CancellationToken ct = default)
    {
        if (!IsConnected) return "Error: Not connected";

        var actionId = Guid.NewGuid().ToString("N")[..8];
        var tcs = new TaskCompletionSource<Dictionary<string, string>>();
        _pendingActions[actionId] = tcs;

        try
        {
            await _sendLock.WaitAsync(ct);
            try
            {
                await _writer!.WriteLineAsync($"Action: {action}");
                await _writer.WriteLineAsync($"ActionID: {actionId}");
                foreach (var param in parameters)
                {
                    await _writer.WriteLineAsync($"{param.Key}: {param.Value}");
                }
                await _writer.WriteLineAsync();
            }
            finally
            {
                _sendLock.Release();
            }

            var completed = await Task.WhenAny(tcs.Task, Task.Delay(_config.CommandTimeoutMs, ct));
            if (completed == tcs.Task)
            {
                var result = await tcs.Task;
                return result.TryGetValue("Response", out var resp) ? resp : "OK";
            }
            return "Error: Timeout";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AMI SendAction failed: {Action}", action);
            return $"Error: {ex.Message}";
        }
        finally
        {
            _pendingActions.TryRemove(actionId, out _);
        }
    }

    public async Task<bool> MonitorChannelAsync(string channel, string filename, CancellationToken ct = default)
    {
        var result = await SendActionAsync("Monitor", new Dictionary<string, string>
        {
            ["Channel"] = channel,
            ["File"] = filename,
            ["Mix"] = "true"
        }, ct);
        return result == "Success";
    }

    public async Task<bool> StopMonitorAsync(string channel, CancellationToken ct = default)
    {
        var result = await SendActionAsync("StopMonitor", new Dictionary<string, string>
        {
            ["Channel"] = channel
        }, ct);
        return result == "Success";
    }

    public async Task<Dictionary<string, string>?> GetChannelVariableAsync(string channel, string variable, CancellationToken ct = default)
    {
        var actionId = Guid.NewGuid().ToString("N")[..8];
        var tcs = new TaskCompletionSource<Dictionary<string, string>>();
        _pendingActions[actionId] = tcs;

        await _sendLock.WaitAsync(ct);
        try
        {
            await _writer!.WriteLineAsync("Action: GetVar");
            await _writer.WriteLineAsync($"ActionID: {actionId}");
            await _writer.WriteLineAsync($"Channel: {channel}");
            await _writer.WriteLineAsync($"Variable: {variable}");
            await _writer.WriteLineAsync();
        }
        finally
        {
            _sendLock.Release();
        }

        var completed = await Task.WhenAny(tcs.Task, Task.Delay(_config.CommandTimeoutMs, ct));
        if (completed == tcs.Task)
        {
            var result = await tcs.Task;
            return result;
        }
        return null;
    }

    public async Task<List<Dictionary<string, string>>> GetChannelsAsync(CancellationToken ct = default)
    {
        var channels = new List<Dictionary<string, string>>();
        var result = await SendActionAsync("CoreShowChannels", new Dictionary<string, string>(), ct);
        return channels;
    }

    private async Task ListenLoopAsync(CancellationToken ct)
    {
        _logger.LogInformation("AMI Listen loop started");

        try
        {
            while (!ct.IsCancellationRequested && IsConnected)
            {
                var line = await _reader!.ReadLineAsync(ct);
                if (line == null) break;

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("Event: ") || line.StartsWith("Response: "))
                {
                    var evt = new AsteriskEvent();
                    var firstLine = line;

                    if (firstLine.StartsWith("Event: "))
                    {
                        evt.Event = firstLine["Event: ".Length..].Trim();
                    }
                    else if (firstLine.StartsWith("Response: "))
                    {
                        evt.Headers["Response"] = firstLine["Response: ".Length..].Trim();
                    }

                    // Read remaining headers
                    while (true)
                    {
                        var headerLine = await _reader.ReadLineAsync(ct);
                        if (headerLine == null || string.IsNullOrWhiteSpace(headerLine))
                            break;

                        var colonIdx = headerLine.IndexOf(':');
                        if (colonIdx > 0)
                        {
                            var key = headerLine[..colonIdx].Trim();
                            var value = headerLine[(colonIdx + 1)..].Trim();
                            evt.Headers[key] = value;
                        }
                    }

                    // Handle action responses
                    if (evt.Headers.TryGetValue("ActionID", out var actionId) &&
                        _pendingActions.TryGetValue(actionId, out var tcs))
                    {
                        tcs.TrySetResult(evt.Headers);
                    }

                    // Raise event
                    OnEvent?.Invoke(evt);

                    if (!string.IsNullOrEmpty(evt.Event))
                    {
                        _logger.LogDebug("AMI Event: {Event}", evt.Event);
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AMI Listen loop error");
        }

        _logger.LogInformation("AMI Listen loop ended");
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _reader?.Dispose();
        _writer?.Dispose();
        _stream?.Dispose();
        _tcpClient?.Dispose();
        _sendLock.Dispose();
        _cts?.Dispose();
    }
}

public class AsteriskAmiConfig
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 5038;
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = "admin";
    public int CommandTimeoutMs { get; set; } = 5000;
    public string RecordingPath { get; set; } = "/var/spool/asterisk/monitor";
    public string TrunkSuffix { get; set; } = "inmarsat";
}
