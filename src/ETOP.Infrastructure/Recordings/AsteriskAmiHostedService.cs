using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Recordings;

public class AsteriskAmiHostedService : BackgroundService
{
    private readonly IAsteriskAmiClient _amiClient;
    private readonly ILogger<AsteriskAmiHostedService> _logger;

    public AsteriskAmiHostedService(IAsteriskAmiClient amiClient, ILogger<AsteriskAmiHostedService> logger)
    {
        _amiClient = amiClient;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Asterisk AMI Hosted Service starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_amiClient.IsConnected)
                {
                    _logger.LogInformation("Connecting to Asterisk AMI...");
                    var connected = await _amiClient.ConnectAsync(stoppingToken);
                    if (connected)
                        _logger.LogInformation("Connected to Asterisk AMI");
                    else
                        _logger.LogWarning("Failed to connect to Asterisk AMI, retrying in 15s");
                }

                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AMI hosted service error");
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
        }

        await _amiClient.DisconnectAsync();
        _logger.LogInformation("Asterisk AMI Hosted Service stopped");
    }
}
