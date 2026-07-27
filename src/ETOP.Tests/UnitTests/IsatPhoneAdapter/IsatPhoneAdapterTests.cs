using ETOP.IsatPhoneAdapter;
using ETOP.IsatPhoneAdapter.Models;
using Xunit;

namespace ETOP.Tests.UnitTests.IsatPhoneAdapter;

public class IsatPhoneAdapterMetadataTests
{
    [Fact]
    public void Adapter_Has_Correct_Metadata()
    {
        var adapter = new ETOP.IsatPhoneAdapter.IsatPhoneAdapter();

        Assert.Equal("isatphone-adapter", adapter.AdapterId);
        Assert.Equal("Beam IsatDock 2 + IsatPhone 2", adapter.DisplayName);
        Assert.Equal("1.0.0", adapter.Version);
        Assert.Equal("Beam", adapter.Manufacturer);
    }

    [Fact]
    public void Adapter_Supports_Correct_Device_Types()
    {
        var adapter = new ETOP.IsatPhoneAdapter.IsatPhoneAdapter();

        Assert.Contains("isatphone-2", adapter.SupportedDeviceTypes);
        Assert.Contains("isatdock-2", adapter.SupportedDeviceTypes);
        Assert.Contains("beam-isatdock", adapter.SupportedDeviceTypes);
    }

    [Fact]
    public void Adapter_Has_Correct_Capabilities()
    {
        var adapter = new ETOP.IsatPhoneAdapter.IsatPhoneAdapter();

        Assert.True(adapter.Capabilities.SupportsRealTimeTelemetry);
        Assert.True(adapter.Capabilities.SupportsCommandExecution);
        Assert.True(adapter.Capabilities.SupportsDeviceDiscovery);
        Assert.False(adapter.Capabilities.SupportsFirmwareUpdate);
        Assert.False(adapter.Capabilities.SupportsRemoteConfig);
    }

    [Fact]
    public void Adapter_Supports_Serial_Protocol()
    {
        var adapter = new ETOP.IsatPhoneAdapter.IsatPhoneAdapter();

        Assert.Contains("Serial", adapter.Capabilities.Protocols);
        Assert.Contains("AT", adapter.Capabilities.Protocols);
    }
}

public class AtCommandTests
{
    [Fact]
    public void AtCommand_Creates_Correct_Command()
    {
        var cmd = new AtCommand { Command = "AT+CSQ" };
        Assert.Equal("AT+CSQ", cmd.FullCommand);
    }

    [Fact]
    public void AtCommand_With_Parameters()
    {
        var cmd = new AtCommand { Command = "AT+COPS", Parameters = "=1" };
        Assert.Equal("AT+COPS=1", cmd.FullCommand);
    }

    [Fact]
    public void AtCommands_Static_Has_All_Basic_Commands()
    {
        Assert.Equal("AT", AtCommands.AT.Command);
        Assert.Equal("ATI", AtCommands.ATI.Command);
        Assert.Equal("AT+CSQ", AtCommands.CSQ.Command);
        Assert.Equal("AT+CREG?", AtCommands.CREG.Command);
        Assert.Equal("AT+CPIN?", AtCommands.CPIN.Command);
        Assert.Equal("AT+GSN", AtCommands.GSN.Command);
    }

    [Fact]
    public void AtCommand_Default_Timeout_Is_5_Seconds()
    {
        var cmd = new AtCommand { Command = "AT" };
        Assert.Equal(TimeSpan.FromSeconds(5), cmd.Timeout);
    }
}

public class SignalQualityTests
{
    [Fact]
    public void SignalQuality_FromResponse_Parses_Correctly()
    {
        var sq = SignalQuality.FromResponse("20,0");
        Assert.Equal(20, sq.Rssi);
        Assert.Equal(0, sq.Ber);
        Assert.Equal("Excellent", sq.SignalLevel);
        Assert.True(sq.IsValid);
    }

    [Fact]
    public void SignalQuality_FromResponse_Low_Signal()
    {
        var sq = SignalQuality.FromResponse("5,3");
        Assert.Equal(5, sq.Rssi);
        Assert.Equal(3, sq.Ber);
        Assert.Equal("Poor", sq.SignalLevel);
    }

    [Fact]
    public void SignalQuality_FromResponse_Invalid_Format()
    {
        var sq = SignalQuality.FromResponse("invalid");
        Assert.Equal(0, sq.Rssi);
        Assert.Equal("Unknown", sq.SignalLevel);
    }

    [Theory]
    [InlineData(25, "Excellent")]
    [InlineData(18, "Good")]
    [InlineData(12, "Fair")]
    [InlineData(7, "Poor")]
    [InlineData(2, "No Signal")]
    public void SignalQuality_Returns_Correct_Level(int rssi, string expectedLevel)
    {
        var sq = SignalQuality.FromResponse($"{rssi},0");
        Assert.Equal(expectedLevel, sq.SignalLevel);
    }
}

public class AtResponseTests
{
    [Fact]
    public void AtResponse_Ok_Creates_Successful_Response()
    {
        var response = AtResponse.Ok("AT", "AT\r\nOK", TimeSpan.FromMilliseconds(100));
        Assert.True(response.Success);
        Assert.Equal("AT", response.Command);
        Assert.Equal("AT\r\nOK", response.RawResponse);
    }

    [Fact]
    public void AtResponse_Error_Creates_Failed_Response()
    {
        var response = AtResponse.CreateError("AT", "AT\r\nERROR", "Failed", TimeSpan.FromMilliseconds(100));
        Assert.False(response.Success);
        Assert.Equal("Failed", response.Error);
    }

    [Fact]
    public void AtResponse_DataResponse_Includes_Data()
    {
        var response = AtResponse.DataResponse("AT+CSQ", "+CSQ: 20,0\r\nOK", "20,0", TimeSpan.FromMilliseconds(100));
        Assert.True(response.Success);
        Assert.Equal("20,0", response.Data);
    }
}
