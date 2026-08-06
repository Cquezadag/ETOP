namespace ETOP.Infrastructure.Recordings;

public class AsteriskCallConfig
{
    public bool Enabled { get; set; } = true;
    public string OriginateExtension { get; set; } = "1003";
    public string OriginateContext { get; set; } = "from-internal";
    public string DialPrefix { get; set; } = "9";
    public string SipTrunk { get; set; } = "addpac_isatdock";
    public string SipTrunkHost { get; set; } = "192.168.10.22";
    public int CallTimeoutSeconds { get; set; } = 120;
    public int CallCooldownSeconds { get; set; } = 5;
    public string RemoteRecordingPath { get; set; } = "/var/spool/asterisk/monitor";
    public string LocalRecordingPath { get; set; } = "C:\\ETOP\\recordings";
    public bool FetchFromRemote { get; set; } = true;
    public string SshHost { get; set; } = "192.168.10.15";
    public int SshPort { get; set; } = 22;
    public string SshUser { get; set; } = "root";
    public string SshPassword { get; set; } = "";
}
