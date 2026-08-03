using ETOP.AdapterSDK.Base;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.Enums;
using ETOP.Domain.Devices.ValueObjects;

namespace ETOP.MockAdapter;

public class MockDeviceAdapter : AdapterBase
{
    public override string AdapterId => "mock-adapter";
    public override string DisplayName => "Mock Device Adapter";
    public override string Version => "2.0.0";
    public override string Manufacturer => "ETOP";

    public override AdapterCapabilities Capabilities => new(
        supportsRealTimeTelemetry: true,
        supportsCommandExecution: true,
        supportsFirmwareUpdate: false,
        supportsRemoteConfig: true,
        supportsDeviceDiscovery: false,
        supportsBulkOps: false,
        protocols: new[] { "TCP", "REST", "AT" }
    );

    public override IReadOnlyList<string> SupportedDeviceTypes => new[]
    {
        "mock-device",
        "mock-sensor",
        "mock-gateway",
        "mock-isatphone",
        "mock-isatdock",
        "mock-iridium",
        "mock-starlink",
        "mock-cisco",
        "mock-huawei"
    };

    private readonly Random _random = new();
    private readonly MockSimulatorState _state = new();
    private readonly List<MockTelemetryPoint> _telemetryBuffer = new();
    private bool _isSimulating;
    private CancellationTokenSource? _simulationCts;

    public MockSimulatorState State => _state;

    protected override Task OnConnectAsync(AdapterConfiguration configuration, CancellationToken cancellationToken)
    {
        _state.IsOnline = true;
        _state.ConnectedAt = DateTime.UtcNow;
        _state.Rssi = _random.Next(10, 25);
        _state.BatteryLevel = _random.Next(60, 100);
        _state.Latitude = -33.8688 + (_random.NextDouble() - 0.5) * 0.01;
        _state.Longitude = 151.2093 + (_random.NextDouble() - 0.5) * 0.01;
        Console.WriteLine($"[MockAdapter] Connected to {configuration.ProtocolEndpoint}");
        Console.WriteLine($"[MockAdapter] Initial state: RSSI={_state.Rssi}dBm Battery={_state.BatteryLevel}% GPS=({_state.Latitude:F4},{_state.Longitude:F4})");
        return Task.CompletedTask;
    }

    protected override Task OnDisconnectAsync(CancellationToken cancellationToken)
    {
        _state.IsOnline = false;
        _state.DisconnectedAt = DateTime.UtcNow;
        StopSimulation();
        Console.WriteLine("[MockAdapter] Disconnected");
        return Task.CompletedTask;
    }

    protected override Task OnHealthCheckAsync(CancellationToken cancellationToken)
    {
        if (!_state.IsOnline)
        {
            throw new InvalidOperationException("Adapter is offline");
        }
        Console.WriteLine($"[MockAdapter] Health check: Online={_state.IsOnline} RSSI={_state.Rssi}dBm Battery={_state.BatteryLevel}%");
        return Task.CompletedTask;
    }

    protected override Task<IConnection> CreateConnectionAsync(AdapterConfiguration configuration, CancellationToken cancellationToken)
    {
        var connection = new MockConnection(configuration.ProtocolEndpoint, _state);
        return Task.FromResult<IConnection>(connection);
    }

    public void StartSimulation(TimeSpan interval)
    {
        if (_isSimulating) return;
        _isSimulating = true;
        _simulationCts = new CancellationTokenSource();
        _ = SimulationLoop(interval, _simulationCts.Token);
    }

    public void StopSimulation()
    {
        _isSimulating = false;
        _simulationCts?.Cancel();
        _simulationCts?.Dispose();
        _simulationCts = null;
    }

    private async Task SimulationLoop(TimeSpan interval, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _state.IsOnline)
        {
            SimulateTelemetryCycle();
            await Task.Delay(interval, cancellationToken);
        }
    }

    private void SimulateTelemetryCycle()
    {
        _state.Rssi = Math.Max(0, Math.Min(30, _state.Rssi + _random.Next(-3, 4)));
        _state.BatteryLevel = Math.Max(0, Math.Min(100, _state.BatteryLevel + _random.Next(-2, 3)));
        _state.Latitude += (_random.NextDouble() - 0.5) * 0.0001;
        _state.Longitude += (_random.NextDouble() - 0.5) * 0.0001;
        _state.Temperature = 20 + (_random.NextDouble() - 0.5) * 10;
        _state.CpuUsage = Math.Max(0, Math.Min(100, 30 + _random.Next(-20, 21)));
        _state.MemoryUsage = Math.Max(0, Math.Min(100, 50 + _random.Next(-15, 16)));
        _state.LastTelemetryAt = DateTime.UtcNow;

        var point = new MockTelemetryPoint
        {
            Timestamp = DateTime.UtcNow,
            Rssi = _state.Rssi,
            BatteryLevel = _state.BatteryLevel,
            Latitude = _state.Latitude,
            Longitude = _state.Longitude,
            Temperature = _state.Temperature,
            CpuUsage = _state.CpuUsage,
            MemoryUsage = _state.MemoryUsage
        };

        _telemetryBuffer.Add(point);
        if (_telemetryBuffer.Count > 1000)
            _telemetryBuffer.RemoveAt(0);

        Console.WriteLine($"[MockAdapter] Telemetry: RSSI={_state.Rssi}dBm Battery={_state.BatteryLevel}% Temp={_state.Temperature:F1}°C CPU={_state.CpuUsage:F0}% Mem={_state.MemoryUsage:F0}%");
    }

    public MockTelemetryPoint? GetLatestTelemetry()
    {
        return _telemetryBuffer.LastOrDefault();
    }

    public IReadOnlyList<MockTelemetryPoint> GetTelemetryHistory(int count = 100)
    {
        return _telemetryBuffer.TakeLast(Math.Min(count, _telemetryBuffer.Count)).ToList().AsReadOnly();
    }

    public MockAlarmEvent? SimulateAlarm(string alarmType, string severity)
    {
        if (!_state.IsOnline) return null;

        var alarm = new MockAlarmEvent
        {
            AlarmId = Guid.NewGuid().ToString("N")[..8],
            AlarmType = alarmType,
            Severity = severity,
            Message = $"Mock alarm: {alarmType} at {DateTime.UtcNow:HH:mm:ss}",
            Timestamp = DateTime.UtcNow,
            Latitude = _state.Latitude,
            Longitude = _state.Longitude
        };

        _state.ActiveAlarms.Add(alarm);
        Console.WriteLine($"[MockAdapter] ALARM: [{severity}] {alarmType} - {alarm.Message}");
        return alarm;
    }

    public MockCallEvent? SimulateIncomingCall()
    {
        if (!_state.IsOnline || !_state.IsCallEnabled) return null;

        var call = new MockCallEvent
        {
            CallId = Guid.NewGuid().ToString("N")[8..16],
            CallerNumber = $"+{_random.Next(100, 999)}{_random.Next(100, 999)}{_random.Next(1000, 9999)}",
            Direction = "Incoming",
            Status = "Ringing",
            Timestamp = DateTime.UtcNow
        };

        _state.LastCallAt = DateTime.UtcNow;
        _state.TotalCalls++;
        Console.WriteLine($"[MockAdapter] INCOMING CALL from {call.CallerNumber}");
        return call;
    }

    public MockCallEvent? SimulateOutgoingCall(string number)
    {
        if (!_state.IsOnline || !_state.IsCallEnabled) return null;

        var call = new MockCallEvent
        {
            CallId = Guid.NewGuid().ToString("N")[8..16],
            CallerNumber = number,
            Direction = "Outgoing",
            Status = "Dialing",
            Timestamp = DateTime.UtcNow
        };

        _state.LastCallAt = DateTime.UtcNow;
        _state.TotalCalls++;
        Console.WriteLine($"[MockAdapter] OUTGOING CALL to {number}");
        return call;
    }

    public void SetOnline(bool online) => _state.IsOnline = online;
    public void SetRssi(int rssi) => _state.Rssi = Math.Max(0, Math.Min(30, rssi));
    public void SetBatteryLevel(int level) => _state.BatteryLevel = Math.Max(0, Math.Min(100, level));
    public void SetCallEnabled(bool enabled) => _state.IsCallEnabled = enabled;
}

public class MockSimulatorState
{
    public bool IsOnline { get; set; }
    public bool IsCallEnabled { get; set; } = true;
    public int Rssi { get; set; } = 20;
    public int BatteryLevel { get; set; } = 85;
    public double Latitude { get; set; } = -33.8688;
    public double Longitude { get; set; } = 151.2093;
    public double Temperature { get; set; } = 22.5;
    public double CpuUsage { get; set; } = 35;
    public double MemoryUsage { get; set; } = 52;
    public DateTime? ConnectedAt { get; set; }
    public DateTime? DisconnectedAt { get; set; }
    public DateTime? LastTelemetryAt { get; set; }
    public DateTime? LastCallAt { get; set; }
    public int TotalCalls { get; set; }
    public List<MockAlarmEvent> ActiveAlarms { get; } = new();
}

public class MockTelemetryPoint
{
    public DateTime Timestamp { get; init; }
    public int Rssi { get; init; }
    public int BatteryLevel { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public double Temperature { get; init; }
    public double CpuUsage { get; init; }
    public double MemoryUsage { get; init; }
}

public class MockAlarmEvent
{
    public string AlarmId { get; init; } = string.Empty;
    public string AlarmType { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
}

public class MockCallEvent
{
    public string CallId { get; init; } = string.Empty;
    public string CallerNumber { get; init; } = string.Empty;
    public string Direction { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}

public class MockConnection : ConnectionBase
{
    private readonly MockSimulatorState _state;
    private readonly Random _random = new();
    public override ConnectionType Type => ConnectionType.TCP;

    public MockConnection(string endpoint, MockSimulatorState state) : base(endpoint)
    {
        _state = state;
        IsConnected = true;
    }

    protected override Task OnTestConnectionAsync(CancellationToken cancellationToken)
    {
        if (!_state.IsOnline)
            throw new InvalidOperationException("Mock connection is offline");
        return Task.CompletedTask;
    }

    protected override Task OnSendAsync(byte[] data, CancellationToken cancellationToken)
    {
        Console.WriteLine($"[MockConnection] Sent {data.Length} bytes");
        return Task.CompletedTask;
    }

    protected override Task<byte[]> OnReceiveAsync(CancellationToken cancellationToken)
    {
        var response = System.Text.Encoding.UTF8.GetBytes($"MOCK_RESPONSE_{DateTime.UtcNow.Ticks}");
        Console.WriteLine($"[MockConnection] Received {response.Length} bytes");
        return Task.FromResult(response);
    }

    protected override Task<byte[]> OnSendAndReceiveAsync(byte[] data, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        var command = System.Text.Encoding.UTF8.GetString(data).Trim();
        Console.WriteLine($"[MockConnection] Executing command: {command}");

        var result = ExecuteMockCommand(command);
        var responseBytes = System.Text.Encoding.UTF8.GetBytes(result);

        Console.WriteLine($"[MockConnection] Response: {result}");
        return Task.FromResult(responseBytes);
    }

    private string ExecuteMockCommand(string command)
    {
        var upperCommand = command.ToUpperInvariant();

        if (upperCommand.StartsWith("ECHO "))
        {
            return $"OK:{command[5..]}";
        }

        if (upperCommand == "GET_STATUS")
            return $"STATUS:Online=true,RSSI={_state.Rssi},Battery={_state.BatteryLevel}%,GPS=({_state.Latitude:F4},{_state.Longitude:F4}),Temperature={_state.Temperature:F1}C,CPU={_state.CpuUsage:F0}%,Memory={_state.MemoryUsage:F0}%,Alarms={_state.ActiveAlarms.Count},Calls={_state.TotalCalls}";

        if (upperCommand == "GET_TELEMETRY")
            return $"TELEMETRY:RSSI={_state.Rssi},Battery={_state.BatteryLevel},Lat={_state.Latitude:F6},Lon={_state.Longitude:F6},Temp={_state.Temperature:F1},CPU={_state.CpuUsage:F1},Mem={_state.MemoryUsage:F1}";

        if (upperCommand == "GET_RSSI") return $"RSSI:{_state.Rssi}";
        if (upperCommand == "GET_BATTERY") return $"BATTERY:{_state.BatteryLevel}";
        if (upperCommand == "GET_GPS") return $"GPS:{_state.Latitude:F6},{_state.Longitude:F6}";

        // Mock AT Commands for Poller
        if (upperCommand == "CPAS")
            return $"+CPAS: 0\r\nOK";
            
        if (upperCommand == "CSQ")
            return $"+CSQ: {_state.Rssi},99\r\nOK";
            
        if (upperCommand == "CREG")
            return $"+CREG: 0,1\r\nOK";
            
        if (upperCommand == "CPIN")
            return $"+CPIN: READY\r\nOK";

        if (upperCommand == "GET_ALARMS")
            return _state.ActiveAlarms.Count > 0
                ? $"ALARMS:{string.Join(";", _state.ActiveAlarms.Select(a => $"{a.AlarmType}:{a.Severity}"))}"
                : "ALARMS:NONE";

        if (upperCommand == "RESTART") return "OK:Device will restart in 5 seconds";
        if (upperCommand == "STOP_SIMULATION") return "OK:Simulation stopped";
        if (upperCommand == "START_SIMULATION") return "OK:Simulation started";

        if (upperCommand.StartsWith("SET_RSSI ") && int.TryParse(upperCommand[9..], out var rssi))
        {
            _state.Rssi = Math.Clamp(rssi, 0, 30);
            return $"OK:RSSI set to {_state.Rssi}";
        }

        if (upperCommand.StartsWith("SET_BATTERY ") && int.TryParse(upperCommand[12..], out var level))
        {
            _state.BatteryLevel = Math.Clamp(level, 0, 100);
            return $"OK:Battery set to {_state.BatteryLevel}%";
        }

        if (upperCommand.StartsWith("SET_ONLINE ") && bool.TryParse(upperCommand[11..], out var online))
        {
            _state.IsOnline = online;
            return $"OK:Online set to {online}";
        }

        if (upperCommand.StartsWith("TRIGGER_ALARM "))
        {
            var parts = upperCommand[14..].Split(' ', 2);
            var alarmType = parts.Length > 0 ? parts[0] : "UNKNOWN";
            var severity = parts.Length > 1 ? parts[1] : "MEDIUM";
            _state.ActiveAlarms.Add(new MockAlarmEvent
            {
                AlarmId = Guid.NewGuid().ToString("N")[..8],
                AlarmType = alarmType,
                Severity = severity,
                Message = $"Mock alarm: {alarmType}",
                Timestamp = DateTime.UtcNow
            });
            return $"OK:Alarm {alarmType} triggered with severity {severity}";
        }

        if (upperCommand.StartsWith("MAKE_CALL "))
        {
            var number = command[10..];
            _state.TotalCalls++;
            _state.LastCallAt = DateTime.UtcNow;
            return $"OK:Call initiated to {number}";
        }

        return $"ERROR:Unknown command '{command}'";
    }
}
