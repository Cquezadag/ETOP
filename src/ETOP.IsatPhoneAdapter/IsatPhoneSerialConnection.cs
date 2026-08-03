using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Enums;

namespace ETOP.IsatPhoneAdapter;

public class IsatPhoneSerialConnection : IConnection
{
    private static readonly Dictionary<string, string> CommandMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CSQ"] = "AT+CSQ",
        ["GSN"] = "AT+GSN",
        ["CREG"] = "AT+CREG?",
        ["CPIN"] = "AT+CPIN?",
        ["CPAS"] = "AT+CPAS",
        ["CLCC"] = "AT+CLCC",
        ["ATH"] = "ATH",
        ["ATA"] = "ATA",
    };

    private SerialPort? _serialPort;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    public string ConnectionId { get; } = Guid.NewGuid().ToString();
    public ConnectionType Type => ConnectionType.Serial;
    public bool IsConnected => _serialPort?.IsOpen ?? false;
    public string Endpoint { get; }
    public DateTime ConnectedAt { get; }
    public DateTime? LastActivityAt { get; private set; }

    public IsatPhoneSerialConnection(string endpoint)
    {
        Endpoint = endpoint;
        ConnectedAt = DateTime.UtcNow;
    }

    public Task<ConnectionTestResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        if (!_lock.Wait(TimeSpan.FromSeconds(5)))
        {
            return Task.FromResult(new ConnectionTestResult
            {
                Success = false,
                Error = "Could not acquire COM port lock"
            });
        }
        try
        {
            if (_serialPort == null || !_serialPort.IsOpen)
            {
                return Task.FromResult(new ConnectionTestResult
                {
                    Success = false,
                    Error = "Port not open"
                });
            }

            _serialPort.DiscardInBuffer();
            _serialPort.Write("AT\r");
            Thread.Sleep(100);

            var response = ReadResponse();
            stopwatch.Stop();

            var success = response.Contains("OK");
            return Task.FromResult(new ConnectionTestResult
            {
                Success = success,
                Error = success ? null : "No OK response",
                Latency = stopwatch.Elapsed
            });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return Task.FromResult(new ConnectionTestResult
            {
                Success = false,
                Error = ex.Message,
                Latency = stopwatch.Elapsed
            });
        }
        finally { _lock.Release(); }
    }

    public Task SendAsync(byte[] data, CancellationToken cancellationToken = default)
    {
        if (!_lock.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Could not acquire COM port lock");
        try
        {
            if (_serialPort == null || !_serialPort.IsOpen)
                throw new InvalidOperationException("Port not open");

            _serialPort.Write(data, 0, data.Length);
            LastActivityAt = DateTime.UtcNow;
        }
        finally { _lock.Release(); }
        return Task.CompletedTask;
    }

    public Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        if (!_lock.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Could not acquire COM port lock");
        try
        {
            if (_serialPort == null || !_serialPort.IsOpen)
                throw new InvalidOperationException("Port not open");

            var response = ReadResponse();
            LastActivityAt = DateTime.UtcNow;
            return Task.FromResult(Encoding.UTF8.GetBytes(response));
        }
        finally { _lock.Release(); }
    }

    public Task<byte[]> SendAndReceiveAsync(byte[] data, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var lockTimeout = TimeSpan.FromSeconds(5);
        if (!_lock.Wait(lockTimeout))
            throw new TimeoutException($"Could not acquire COM port lock within {lockTimeout.TotalSeconds}s (port busy)");

        try
        {
            if (_serialPort == null || !_serialPort.IsOpen)
                throw new InvalidOperationException("Port not open");

            _serialPort.DiscardInBuffer();
            var rawCommand = Encoding.UTF8.GetString(data);
            var trimmed = rawCommand.Trim();
            string atCommand;
            bool isVoiceDial = false;
            if (CommandMap.TryGetValue(trimmed, out var mapped))
            {
                atCommand = mapped;
            }
            else if (trimmed.StartsWith("ATD ", StringComparison.OrdinalIgnoreCase) ||
                     trimmed.StartsWith("ATD+", StringComparison.OrdinalIgnoreCase))
            {
                var number = trimmed.Substring(3).TrimStart().TrimEnd(';');
                atCommand = "ATD" + number + ";";
                isVoiceDial = true;
                _serialPort.Write("ATH\r");
                Thread.Sleep(1000);
                _serialPort.DiscardInBuffer();
            }
            else
            {
                atCommand = trimmed;
            }
            _serialPort.Write(atCommand + "\r");
            LastActivityAt = DateTime.UtcNow;

            var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(10);
            var deadline = DateTime.UtcNow + effectiveTimeout;

            var response = new StringBuilder();
            while (DateTime.UtcNow < deadline)
            {
                if (_serialPort.BytesToRead > 0)
                {
                    var buffer = new byte[4096];
                    var bytesRead = _serialPort.Read(buffer, 0, buffer.Length);
                    response.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));

                    var responseStr = response.ToString();
                    if (isVoiceDial)
                    {
                        if (responseStr.Contains("NO CARRIER") ||
                            responseStr.Contains("BUSY") ||
                            responseStr.Contains("NO ANSWER") ||
                            responseStr.Contains("CONNECT") ||
                            responseStr.Contains("ERROR") ||
                            Regex.IsMatch(responseStr, @"\+SKCCSI:.*,\b6\b,") ||
                            Regex.IsMatch(responseStr, @"\+CIEV: 2,0\b"))
                            break;
                    }
                    else
                    {
                        if (responseStr.Contains("OK") || responseStr.Contains("ERROR"))
                            break;
                    }
                }
                else
                {
                    Thread.Sleep(10);
                }
            }

            return Task.FromResult(Encoding.UTF8.GetBytes(response.ToString()));
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Open(int baudRate = 19200, int dataBits = 8, Parity parity = Parity.None, StopBits stopBits = StopBits.One)
    {
        if (!_lock.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Could not acquire COM port lock");
        try
        {
            var portName = Endpoint;
            _serialPort = new SerialPort(portName, baudRate, parity, dataBits, stopBits)
            {
                ReadTimeout = 500,
                WriteTimeout = 500,
                DtrEnable = true,
                RtsEnable = true
            };
            _serialPort.Open();
            _serialPort.DiscardInBuffer();
            _serialPort.DiscardOutBuffer();
        }
        finally { _lock.Release(); }
    }

    public void Close()
    {
        if (!_lock.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Could not acquire COM port lock");
        try
        {
            if (_serialPort?.IsOpen == true)
            {
                _serialPort.Close();
            }
            _serialPort?.Dispose();
            _serialPort = null;
        }
        finally { _lock.Release(); }
    }

    public string SendAtCommand(string command, TimeSpan? timeout = null)
    {
        if (!_lock.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Could not acquire COM port lock");
        try
        {
            if (_serialPort == null || !_serialPort.IsOpen)
                throw new InvalidOperationException("Port not open");

            _serialPort.DiscardInBuffer();
            _serialPort.Write(command + "\r");
            LastActivityAt = DateTime.UtcNow;

            var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(5);
            var deadline = DateTime.UtcNow + effectiveTimeout;

            var response = new StringBuilder();
            while (DateTime.UtcNow < deadline)
            {
                if (_serialPort.BytesToRead > 0)
                {
                    var buffer = new byte[1024];
                    var bytesRead = _serialPort.Read(buffer, 0, buffer.Length);
                    response.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));

                    var responseStr = response.ToString();
                    if (responseStr.Contains("OK") || responseStr.Contains("ERROR"))
                        break;
                }
                else
                {
                    Thread.Sleep(10);
                }
            }

            return response.ToString();
        }
        finally { _lock.Release(); }
    }

    private string ReadResponse()
    {
        var response = new StringBuilder();
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);

        while (DateTime.UtcNow < deadline)
        {
            if (_serialPort!.BytesToRead > 0)
            {
                var buffer = new byte[1024];
                var bytesRead = _serialPort.Read(buffer, 0, buffer.Length);
                response.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));

                var responseStr = response.ToString();
                if (responseStr.Contains("OK") || responseStr.Contains("ERROR"))
                    break;
            }
            else
            {
                Thread.Sleep(10);
            }
        }

        return response.ToString();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Close();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
