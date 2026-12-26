namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe4")]
public class FastFeedFeedEurope4ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "185.38.148.39";

	public const string DefaultName = "WPFast Sources | Linux Europe Prime V";

	public const int DefaultPort = 13306;

	public const string DefaultBroker = "WPFast Sources | Linux Europe Prime V";

	public FastFeedFeedEurope4ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "185.38.148.39";
		Name = "WPFast Sources | Linux Europe Prime V";
		Port = 13306;
		Broker = "WPFast Sources | Linux Europe Prime V";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe Prime V";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope4ConnectionModel());
	}
}
