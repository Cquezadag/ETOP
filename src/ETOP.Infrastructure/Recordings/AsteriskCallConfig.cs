namespace ETOP.Infrastructure.Recordings;

public class AsteriskCallConfig
{
    public bool Enabled { get; set; } = true;
    public string OriginateExtension { get; set; } = "1003";
    public string OriginateContext { get; set; } = "from-internal";
    public string DialPrefix { get; set; } = "9";
    public string SipTrunk { get; set; } = "addpac_isatdock";
    public int CallTimeoutSeconds { get; set; } = 30;
}
