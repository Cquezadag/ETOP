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
                    {
                        _logger.LogInformation("Connected to Asterisk AMI");
                        await EnsureEtopOutboundContextAsync(stoppingToken);
                    }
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

    private async Task EnsureEtopOutboundContextAsync(CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Creating etop-outbound dialplan context on FreePBX...");

            // Check if context already exists
            var check = await _amiClient.ExecuteCliCommandAsync(
                "dialplan show _X.@etop-outbound", ct);

            if (check.Contains("etop-outbound") && check.Contains("Answer"))
            {
                _logger.LogInformation("etop-outbound context already exists");
                return;
            }

            // Create the context: just Answer + MusicOnHold.
            // ;2 runs this context (no PJSIP dial), ;1 runs Application:Dial.
            // This prevents double-leg: only ;1 creates the PJSIP channel.
            var r1 = await _amiClient.ExecuteCliCommandAsync(
                "dialplan add extension _X.,1,Answer(),1 etop-outbound", ct);
            _logger.LogInformation("dialplan add Answer: {Result}", r1?.Trim());

            var r2 = await _amiClient.ExecuteCliCommandAsync(
                "dialplan add extension _X.,n,MusicOnHold(etop-silence),1 etop-outbound", ct);
            _logger.LogInformation("dialplan add MusicOnHold: {Result}", r2?.Trim());

            // NOTE: Do NOT call "dialplan reload" here. CLI-added contexts are
            // ephemeral and get wiped by reload. They persist in running dialplan
            // until the next reload. We recreate on each AMI reconnection.

            _logger.LogInformation("etop-outbound context created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create etop-outbound context");
        }
    }
}
