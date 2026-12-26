namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe5")]
public class FastFeedFeedEurope5ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "185.38.151.26";

	public const string DefaultName = "WPFast Sources | Linux Europe Futures";

	public const int DefaultPort = 13305;

	public const string DefaultBroker = "WPFast Sources | Linux Europe Futures";

	public FastFeedFeedEurope5ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "185.38.151.26";
		Name = "WPFast Sources | Linux Europe Futures";
		Port = 13305;
		Broker = "WPFast Sources | Linux Europe Futures";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe Futures";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope5ConnectionModel());
	}
}
