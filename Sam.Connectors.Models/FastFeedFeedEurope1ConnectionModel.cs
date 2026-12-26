namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe")]
public class FastFeedFeedEurope1ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "178.239.170.67";

	public const string DefaultName = "WPFast Sources | Linux Europe FIX";

	public const int DefaultPort = 13406;

	public const string DefaultBroker = "WPFast Sources | Linux Europe FIX";

	public FastFeedFeedEurope1ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "178.239.170.67";
		Name = "WPFast Sources | Linux Europe FIX";
		Port = 13406;
		Broker = "WPFast Sources | Linux Europe FIX";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe FIX";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope1ConnectionModel());
	}
}
