using System.IdentityModel.Tokens.Jwt;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using ETOP.Infrastructure.Recordings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Renci.SshNet;
using SshConnectionInfo = Renci.SshNet.ConnectionInfo;

namespace ETOP.API.Middleware;

public class AudioStreamMiddleware
{
    private readonly RequestDelegate _next;
    private readonly AsteriskCallConfig _asteriskConfig;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AudioStreamMiddleware> _logger;

    private static readonly HashSet<char> AllowedChannelChars = new(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_/. ");

    public AudioStreamMiddleware(
        RequestDelegate next,
        IOptions<AsteriskCallConfig> asteriskConfig,
        IConfiguration configuration,
        ILogger<AudioStreamMiddleware> logger)
    {
        _next = next;
        _asteriskConfig = asteriskConfig.Value;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path != "/ws/audio/stream")
        {
            await _next(context);
            return;
        }

        // JWT Authentication
        var token = context.Request.Query["token"].FirstOrDefault();
        if (string.IsNullOrEmpty(token) || !ValidateJwtToken(token))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized" });
            return;
        }

        // Channel parameter validation and sanitization
        var channel = context.Request.Query["channel"].FirstOrDefault();
        if (string.IsNullOrEmpty(channel))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = "Missing 'channel' query parameter" });
            return;
        }

        // Sanitize: only allow safe characters
        if (!IsChannelSafe(channel))
        {
            _logger.LogWarning("Rejected unsafe channel parameter: {Channel}", channel);
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = "Invalid channel parameter" });
            return;
        }

        // Path traversal check: reject if channel contains path traversal patterns
        if (channel.Contains("..") || channel.Contains("//"))
        {
            _logger.LogWarning("Rejected channel with path traversal: {Channel}", channel);
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = "Invalid channel parameter" });
            return;
        }

        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = "Expected WebSocket upgrade" });
            return;
        }

        var connectionId = Guid.NewGuid().ToString("N")[..8];
        _logger.LogInformation("Audio stream connected: {ConnectionId}, Channel: {Channel}", connectionId, channel);

        using var ws = await context.WebSockets.AcceptWebSocketAsync();
        await StreamAudioAsync(ws, channel, connectionId, context.RequestAborted);
    }

    private bool ValidateJwtToken(string token)
    {
        try
        {
            var jwtKey = _configuration["Jwt:Key"];
            if (string.IsNullOrEmpty(jwtKey)) return false;

            var handler = new JwtSecurityTokenHandler();
            var validationParams = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"],
                ValidateLifetime = true
            };

            handler.ValidateToken(token, validationParams, out _);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsChannelSafe(string channel)
    {
        foreach (var c in channel)
        {
            if (!AllowedChannelChars.Contains(c)) return false;
        }
        return true;
    }

    private async Task StreamAudioAsync(WebSocket ws, string channel, string connectionId, CancellationToken ct)
    {
        var safeFilename = channel.Replace("/", "_").Replace("-", "_");
        var monitorPath = _asteriskConfig.RemoteRecordingPath.TrimEnd('/');

        var remoteFilePath = await FindLatestMixMonitorFileAsync(monitorPath, safeFilename, ct);
        if (string.IsNullOrEmpty(remoteFilePath))
        {
            _logger.LogWarning("AudioStream: No MixMonitor file found for {Channel}", channel);
            await SendJsonAsync(ws, new { type = "error", message = "No MixMonitor file found" }, ct);
            return;
        }

        _logger.LogInformation("AudioStream: Streaming {File}", remoteFilePath);

        await SendJsonAsync(ws, new
        {
            type = "metadata",
            sampleRate = 8000,
            channels = 1,
            bitsPerSample = 16,
            encoding = "pcm_s16le"
        }, ct);

        var auth = new PasswordAuthenticationMethod(_asteriskConfig.SshUser, _asteriskConfig.SshPassword);
        var connInfo = new SshConnectionInfo(_asteriskConfig.SshHost, _asteriskConfig.SshPort, _asteriskConfig.SshUser, auth);

        using var sshClient = new SshClient(connInfo);
        sshClient.ConnectionInfo.Timeout = TimeSpan.FromSeconds(10);

        try
        {
            sshClient.Connect();
            _logger.LogInformation("AudioStream: SSH connected for {ConnectionId}", connectionId);

            long startByte = 45;
            try
            {
                using var sizeCmd = sshClient.CreateCommand($"stat -c%s \"{remoteFilePath}\"");
                var sizeStr = sizeCmd.Execute().Trim();
                if (long.TryParse(sizeStr, out var size) && size > 45)
                {
                    // 8000Hz 16-bit mono = 16000 bytes/sec. Start near the end of the file.
                    // Backtrack 3 seconds (48000 bytes) to skip connection setup noise.
                    startByte = Math.Max(45, size - 48000); 
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not determine file size, defaulting to start of file.");
            }

            _logger.LogInformation("AudioStream: Starting tail at byte {StartByte} for {ConnectionId}", startByte, connectionId);
            using var cmd = sshClient.CreateCommand($"tail -c +{startByte} -f \"{remoteFilePath}\"");
            cmd.CommandTimeout = Timeout.InfiniteTimeSpan;

            var output = cmd.BeginExecute();

            var buffer = new byte[4096];
            var stream = cmd.OutputStream;
            var consecutiveEmptyReads = 0;
            const int maxEmptyReads = 150;

            while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                if (ws.State != WebSocketState.Open) break;

                if (stream.CanRead && stream.Length > 0)
                {
                    var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct);
                    if (bytesRead > 0)
                    {
                        consecutiveEmptyReads = 0;
                        await ws.SendAsync(
                            new ArraySegment<byte>(buffer, 0, bytesRead),
                            WebSocketMessageType.Binary,
                            true,
                            ct);
                    }
                    else
                    {
                        consecutiveEmptyReads++;
                    }
                }
                else
                {
                    consecutiveEmptyReads++;
                }

                if (consecutiveEmptyReads >= maxEmptyReads)
                {
                    _logger.LogInformation("AudioStream: No data for {Reads} reads, ending", consecutiveEmptyReads);
                    break;
                }

                await Task.Delay(20, ct);
            }

            cmd.EndExecute(output);
            await SendJsonAsync(ws, new { type = "end" }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AudioStream: Error for {ConnectionId}", connectionId);
            try { await SendJsonAsync(ws, new { type = "error", message = ex.Message }, ct); } catch { }
        }
        finally
        {
            if (sshClient.IsConnected) sshClient.Disconnect();
            _logger.LogInformation("AudioStream: Ended for {ConnectionId}", connectionId);
        }
    }

    private async Task<string?> FindLatestMixMonitorFileAsync(string monitorDir, string channelPattern, CancellationToken ct)
    {
        var auth = new PasswordAuthenticationMethod(_asteriskConfig.SshUser, _asteriskConfig.SshPassword);
        var connInfo = new SshConnectionInfo(_asteriskConfig.SshHost, _asteriskConfig.SshPort, _asteriskConfig.SshUser, auth);

        using var sshClient = new SshClient(connInfo);
        sshClient.ConnectionInfo.Timeout = TimeSpan.FromSeconds(10);

        return await Task.Run(() =>
        {
            try
            {
                sshClient.Connect();
                using var sftp = new SftpClient(sshClient.ConnectionInfo);
                sftp.Connect();

                var files = sftp.ListDirectory(monitorDir)
                    .Where(f => !f.IsDirectory
                        && f.Name.Contains(channelPattern, StringComparison.OrdinalIgnoreCase)
                        && (f.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) || f.Name.EndsWith(".raw", StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(f => f.LastWriteTime)
                    .ToList();

                sftp.Disconnect();
                sshClient.Disconnect();

                if (files.Count == 0) return null;
                return $"{monitorDir}/{files[0].Name}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AudioStream: Failed to find file for {Channel}", channelPattern);
                return null;
            }
        }, ct);
    }

    private static async Task SendJsonAsync(WebSocket ws, object data, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
    }
}
