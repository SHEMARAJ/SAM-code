namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe3")]
public class FastFeedFeedEurope3ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "185.38.148.39";

	public const string DefaultName = "WPFast Sources | Linux Europe API";

	public const int DefaultPort = 13305;

	public const string DefaultBroker = "WPFast Sources | Linux Europe API";

	public FastFeedFeedEurope3ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "185.38.148.39";
		Name = "WPFast Sources | Linux Europe API";
		Port = 13305;
		Broker = "WPFast Sources | Linux Europe API";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe API";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope3ConnectionModel());
	}
}
