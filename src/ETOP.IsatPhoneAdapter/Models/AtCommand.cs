namespace ETOP.IsatPhoneAdapter.Models;

public class AtCommand
{
    public string Command { get; init; } = string.Empty;
    public string? Parameters { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(5);
    public string FullCommand => string.IsNullOrEmpty(Parameters) ? Command : $"{Command}{Parameters}";

    public override string ToString() => FullCommand;
}

public class AtResponse
{
    public bool Success { get; init; }
    public string Command { get; init; } = string.Empty;
    public string RawResponse { get; init; } = string.Empty;
    public string? Data { get; init; }
    public string? Error { get; init; }
    public TimeSpan ResponseTime { get; init; }

    public static AtResponse Ok(string command, string raw, TimeSpan responseTime) =>
        new() { Success = true, Command = command, RawResponse = raw, ResponseTime = responseTime };

    public static AtResponse CreateError(string command, string raw, string error, TimeSpan responseTime) =>
        new() { Success = false, Command = command, RawResponse = raw, Error = error, ResponseTime = responseTime };

    public static AtResponse DataResponse(string command, string raw, string data, TimeSpan responseTime) =>
        new() { Success = true, Command = command, RawResponse = raw, Data = data, ResponseTime = responseTime };
}

public class SignalQuality
{
    public int Rssi { get; init; }
    public int Ber { get; init; }
    public string SignalLevel { get; init; } = string.Empty;
    public bool IsValid => Rssi >= 0 && Rssi <= 31;

    public static SignalQuality FromResponse(string data)
    {
        var parts = data.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2 &&
            int.TryParse(parts[0].Trim(), out int rssi) &&
            int.TryParse(parts[1].Trim(), out int ber))
        {
            return new SignalQuality
            {
                Rssi = rssi,
                Ber = ber,
                SignalLevel = rssi switch
                {
                    >= 20 => "Excellent",
                    >= 15 => "Good",
                    >= 10 => "Fair",
                    >= 5 => "Poor",
                    _ => "No Signal"
                }
            };
        }
        return new SignalQuality { Rssi = 0, Ber = 0, SignalLevel = "Unknown" };
    }
}

public class DeviceInfo
{
    public string IMEI { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Revision { get; init; } = string.Empty;
    public string FirmwareVersion { get; init; } = string.Empty;
    public bool IsRegistered { get; init; }
    public int RegistrationStatus { get; init; }
    public bool IsSimReady { get; init; }
    public SignalQuality? Signal { get; init; }
}

public class AtCommands
{
    public static readonly AtCommand AT = new() { Command = "AT", Timeout = TimeSpan.FromSeconds(2) };
    public static readonly AtCommand ATI = new() { Command = "ATI", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand CSQ = new() { Command = "AT+CSQ", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand CREG = new() { Command = "AT+CREG?", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand CPIN = new() { Command = "AT+CPIN?", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand GSN = new() { Command = "AT+GSN", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand COPS = new() { Command = "AT+COPS?", Timeout = TimeSpan.FromSeconds(10) };
    public static readonly AtCommand CNUM = new() { Command = "AT+CNUM", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand CPAS = new() { Command = "AT+CPAS", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand CLCC = new() { Command = "AT+CLCC", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand GPS_STATUS = new() { Command = "AT+GPS?", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand GPS_ENABLE = new() { Command = "AT+GPS=1", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand GPS_DISABLE = new() { Command = "AT+GPS=0", Timeout = TimeSpan.FromSeconds(5) };
    public static readonly AtCommand GPS_POSITION = new() { Command = "AT+GPSR", Timeout = TimeSpan.FromSeconds(10) };
    public static readonly AtCommand UGIND = new() { Command = "AT+UGIND", Timeout = TimeSpan.FromSeconds(10) };

    public static AtCommand Create(string command, string? parameters = null, TimeSpan? timeout = null) =>
        new() { Command = command, Parameters = parameters, Timeout = timeout ?? TimeSpan.FromSeconds(5) };
}
