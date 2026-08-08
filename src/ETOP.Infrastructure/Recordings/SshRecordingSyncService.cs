using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Renci.SshNet;

namespace ETOP.Infrastructure.Recordings;

public interface IRecordingSyncService
{
    Task<bool> SyncRecordingAsync(string remoteFileName, CancellationToken ct = default);
    Task<bool> TestConnectionAsync(CancellationToken ct = default);
    Task<List<string>> ListRemoteRecordingsAsync(CancellationToken ct = default);
    Task<bool> DeleteRemoteRecordingAsync(string remoteFileName, CancellationToken ct = default);
}

public class SshRecordingSyncService : IRecordingSyncService
{
    private readonly AsteriskCallConfig _config;
    private readonly ILogger<SshRecordingSyncService> _logger;

    public SshRecordingSyncService(IOptions<AsteriskCallConfig> config, ILogger<SshRecordingSyncService> logger)
    {
        _config = config.Value;
        _logger = logger;
    }

    public Task<bool> TestConnectionAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            try
            {
                using var client = CreateClient();
                client.Connect();
                var connected = client.IsConnected;
                client.Disconnect();
                _logger.LogInformation("SSH test connection: {Result}", connected ? "OK" : "Failed");
                return connected;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SSH test connection failed");
                return false;
            }
        }, ct);
    }

    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(2, 2);

    public async Task<bool> SyncRecordingAsync(string remoteFileName, CancellationToken ct = default)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!_config.FetchFromRemote)
                    {
                        _logger.LogDebug("FetchFromRemote is disabled");
                        return false;
                    }

                    if (!Directory.Exists(_config.LocalRecordingPath))
                        Directory.CreateDirectory(_config.LocalRecordingPath);

                    using var client = CreateClient();
                    client.Connect();

                    using var sftp = new SftpClient(client.ConnectionInfo);
                    sftp.Connect();

                    var remotePath = _config.RemoteRecordingPath.TrimEnd('/') + "/" + remoteFileName;
                    var localPath = Path.Combine(_config.LocalRecordingPath, remoteFileName);

                    if (File.Exists(localPath))
                    {
                        _logger.LogDebug("Recording {File} already exists locally", remoteFileName);
                        sftp.Disconnect();
                        client.Disconnect();
                        return true;
                    }

                    // Try exact filename first
                    if (sftp.Exists(remotePath))
                    {
                        using var fs = File.Create(localPath);
                        sftp.DownloadFile(remotePath, fs);
                        _logger.LogInformation("Synced recording {File} from {Remote}", remoteFileName, remotePath);
                        sftp.Disconnect();
                        client.Disconnect();
                        return true;
                    }

                    // Try .raw extension (Asterisk Monitor may save as .raw)
                    if (remoteFileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                    {
                        var rawName = remoteFileName[..^4] + ".raw";
                        var rawRemotePath = _config.RemoteRecordingPath.TrimEnd('/') + "/" + rawName;
                        if (sftp.Exists(rawRemotePath))
                        {
                            using var fs = File.Create(localPath);
                            sftp.DownloadFile(rawRemotePath, fs);
                            _logger.LogInformation("Synced recording {File} as .raw from {Remote}", remoteFileName, rawRemotePath);
                            sftp.Disconnect();
                            client.Disconnect();
                            return true;
                        }
                    }

                    _logger.LogWarning("Recording {File} not found on remote server", remoteFileName);
                    sftp.Disconnect();
                    client.Disconnect();
                    return false;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to sync recording {File}", remoteFileName);
                    return false;
                }
            }, ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public Task<List<string>> ListRemoteRecordingsAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            try
            {
                using var client = CreateClient();
                client.Connect();

                using var sftp = new SftpClient(client.ConnectionInfo);
                sftp.Connect();

                var files = sftp.ListDirectory(_config.RemoteRecordingPath)
                    .Where(f => !f.IsDirectory && (f.Name.EndsWith(".wav") || f.Name.EndsWith(".WAV") || f.Name.EndsWith(".raw") || f.Name.EndsWith(".RAW")))
                    .Select(f => f.Name)
                    .ToList();

                sftp.Disconnect();
                client.Disconnect();
                return files;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list remote recordings");
                return new List<string>();
            }
        }, ct);
    }

    public Task<bool> DeleteRemoteRecordingAsync(string remoteFileName, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            try
            {
                using var client = CreateClient();
                client.Connect();

                using var sftp = new SftpClient(client.ConnectionInfo);
                sftp.Connect();

                var remotePath = _config.RemoteRecordingPath.TrimEnd('/') + "/" + remoteFileName;
                if (sftp.Exists(remotePath))
                {
                    sftp.DeleteFile(remotePath);
                    _logger.LogInformation("Deleted remote recording {File}", remotePath);
                }

                sftp.Disconnect();
                client.Disconnect();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete remote recording {File}", remoteFileName);
                return false;
            }
        }, ct);
    }

    private SshClient CreateClient()
    {
        var auth = new PasswordAuthenticationMethod(_config.SshUser, _config.SshPassword);
        var connInfo = new ConnectionInfo(_config.SshHost, _config.SshPort, _config.SshUser, auth);
        return new SshClient(connInfo);
    }
}
