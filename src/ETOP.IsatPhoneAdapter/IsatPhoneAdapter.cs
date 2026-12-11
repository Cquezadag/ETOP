using ETOP.AdapterSDK.Base;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.IsatPhoneAdapter.Models;

namespace ETOP.IsatPhoneAdapter;

public class IsatPhoneAdapter : AdapterBase
{
    public override string AdapterId => "isatphone-adapter";
    public override string DisplayName => "Beam IsatDock 2 + IsatPhone 2";
    public override string Version => "1.0.0";
    public override string Manufacturer => "Beam";

    public override AdapterCapabilities Capabilities => new(
        supportsRealTimeTelemetry: true,
        supportsCommandExecution: true,
        supportsFirmwareUpdate: false,
        supportsRemoteConfig: false,
        supportsDeviceDiscovery: true,
        supportsBulkOps: false,
        protocols: new[] { "Serial", "AT" }
    );

    public override IReadOnlyList<string> SupportedDeviceTypes => new[]
    {
        "isatphone-2",
        "isatdock-2",
        "isatdock-2-pro",
        "beam-isatdock"
    };

    private IsatPhoneSerialConnection? _connection;
    private DeviceInfo? _deviceInfo;
    private readonly object _commandLock = new();

    protected override async Task OnConnectAsync(AdapterConfiguration configuration, CancellationToken cancellationToken)
    {
        if (_connection != null && _connection.IsConnected)
        {
            // Existing port may be open but stuck (write timeouts). Verify before reuse.
            var existingTest = await _connection.TestConnectionAsync(cancellationToken);
            if (existingTest.Success)
                return;

            try
            {
                _connection.Close();
                _connection.Dispose();
            }
            catch
            {
                // Ignore dispose errors on a broken port — we recreate below.
            }
            _connection = null;
            _deviceInfo = null;
        }

        var portName = configuration.ProtocolEndpoint;
        var baudRate = int.TryParse(configuration.Settings.GetValueOrDefault("BaudRate"), out var br) ? br : 19200;

        _connection = new IsatPhoneSerialConnection(portName);
        _connection.Open(baudRate);

        await Task.Delay(1000, cancellationToken);

        var testResult = await _connection.TestConnectionAsync(cancellationToken);
        if (!testResult.Success)
        {
            throw new InvalidOperationException($"Failed to connect to IsatPhone: {testResult.Error}");
        }

        _deviceInfo = await GetDeviceInfoAsync(cancellationToken);
    }

    protected override Task OnDisconnectAsync(CancellationToken cancellationToken)
    {
        _connection?.Close();
        _connection?.Dispose();
        _connection = null;
        _deviceInfo = null;
        return Task.CompletedTask;
    }

    protected override Task OnHealthCheckAsync(CancellationToken cancellationToken)
    {
        if (_connection == null || !_connection.IsConnected)
        {
            throw new InvalidOperationException("Not connected");
        }

        var response = _connection.SendAtCommand("AT");
        if (!response.Contains("OK"))
        {
            throw new InvalidOperationException("Health check failed: No OK response");
        }

        return Task.CompletedTask;
    }

    protected override Task<IConnection> CreateConnectionAsync(AdapterConfiguration configuration, CancellationToken cancellationToken)
    {
        if (_connection == null)
        {
            throw new InvalidOperationException("Connection not established");
        }
        return Task.FromResult<IConnection>(_connection);
    }

    public async Task<AtResponse> SendCommandAsync(AtCommand command, CancellationToken cancellationToken = default)
    {
        if (_connection == null || !_connection.IsConnected)
        {
            return AtResponse.CreateError(command.Command, "", "Not connected", TimeSpan.Zero);
        }

        return await Task.Run(() =>
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            lock (_commandLock)
            {
                var response = _connection.SendAtCommand(command.FullCommand, command.Timeout);
                stopwatch.Stop();

                if (response.Contains("OK"))
                {
                    var data = ExtractData(response);
                    return AtResponse.DataResponse(command.Command, response, data, stopwatch.Elapsed);
                }
                else if (response.Contains("ERROR"))
                {
                    return AtResponse.CreateError(command.Command, response, "AT command error", stopwatch.Elapsed);
                }
                else
                {
                    return AtResponse.CreateError(command.Command, response, "No response", stopwatch.Elapsed);
                }
            }
        }, cancellationToken);
    }

    public async Task<SignalQuality> GetSignalQualityAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendCommandAsync(AtCommands.CSQ, cancellationToken);
        if (response.Success && !string.IsNullOrEmpty(response.Data))
        {
            return SignalQuality.FromResponse(response.Data);
        }
        return new SignalQuality { Rssi = 0, Ber = 0, SignalLevel = "Unknown" };
    }

    public async Task<string> GetIMEIAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendCommandAsync(AtCommands.GSN, cancellationToken);
        return response.Data?.Trim() ?? string.Empty;
    }

    public async Task<DeviceInfo> GetDeviceInfoAsync(CancellationToken cancellationToken = default)
    {
        var imei = await GetIMEIAsync(cancellationToken);
        var signal = await GetSignalQualityAsync(cancellationToken);
        var cregResponse = await SendCommandAsync(AtCommands.CREG, cancellationToken);
        var cpinResponse = await SendCommandAsync(AtCommands.CPIN, cancellationToken);
        var atiResponse = await SendCommandAsync(AtCommands.ATI, cancellationToken);

        var isRegistered = cregResponse.Data?.Contains(",1") == true ||
                          cregResponse.Data?.Contains(",5") == true;

        var isSimReady = cpinResponse.Data?.Contains("READY") == true;

        return new DeviceInfo
        {
            IMEI = imei,
            Manufacturer = "Beam",
            Model = "IsatDock 2",
            Revision = ExtractRevision(atiResponse.Data),
            FirmwareVersion = ExtractFirmwareVersion(atiResponse.Data),
            IsRegistered = isRegistered,
            RegistrationStatus = ExtractRegistrationStatus(cregResponse.Data),
            IsSimReady = isSimReady,
            Signal = signal
        };
    }

    private string ExtractData(string response)
    {
        var lines = response.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var dataLines = lines.Where(l => !l.StartsWith("AT") && l != "OK" && l != "ERROR").ToList();
        return string.Join(",", dataLines);
    }

    private string ExtractRevision(string? atiData)
    {
        if (string.IsNullOrEmpty(atiData)) return string.Empty;
        var lines = atiData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 2 ? lines[2].Trim() : string.Empty;
    }

    private string ExtractFirmwareVersion(string? atiData)
    {
        if (string.IsNullOrEmpty(atiData)) return string.Empty;
        var lines = atiData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 1 ? lines[1].Trim() : string.Empty;
    }

    private int ExtractRegistrationStatus(string? cregData)
    {
        if (string.IsNullOrEmpty(cregData)) return 0;
        var parts = cregData.Split(',');
        if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), out var status))
        {
            return status;
        }
        return 0;
    }
}
