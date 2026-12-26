namespace Sam.Connectors.Models;

[BrokerCode("Private7.Europe6")]
public class FastFeedFeedEurope6ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "136.244.69.128";

	public const string DefaultName = "WPFast Sources | Linux Europe Prime G";

	public const int DefaultPort = 13403;

	public const string DefaultBroker = "WPFast Sources | Linux Europe Prime G";

	public FastFeedFeedEurope6ConnectionModel()
		: base(FastFeedConnectionType.TcpV3)
	{
		Host = "136.244.69.128";
		Name = "WPFast Sources | Linux Europe Prime G";
		Port = 13403;
		Broker = "WPFast Sources | Linux Europe Prime G";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Europe Prime G";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedEurope6ConnectionModel());
	}
}
