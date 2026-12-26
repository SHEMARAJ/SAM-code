namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe2")]
public class FastFeedFeedEurope2ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "178.239.170.67";

	public const string DefaultName = "WPFast Sources | Linux Europe Crypto";

	public const int DefaultPort = 13407;

	public const string DefaultBroker = "WPFast Sources | Linux Europe Crypto";

	public FastFeedFeedEurope2ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "178.239.170.67";
		Name = "WPFast Sources | Linux Europe Crypto";
		Port = 13407;
		Broker = "WPFast Sources | Linux Europe Crypto";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe Crypto";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope2ConnectionModel());
	}
}
