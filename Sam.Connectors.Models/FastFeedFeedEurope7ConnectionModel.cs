namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe7")]
public class FastFeedFeedEurope7ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "185.38.151.26";

	public const string DefaultName = "WPFast Sources | Linux Europe Prime F";

	public const int DefaultPort = 13306;

	public const string DefaultBroker = "WPFast Sources | Linux Europe Prime F";

	public FastFeedFeedEurope7ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "185.38.151.26";
		Name = "WPFast Sources | Linux Europe Prime F";
		Port = 13306;
		Broker = "WPFast Sources | Linux Europe Prime F";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe Prime F";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope7ConnectionModel());
	}
}
