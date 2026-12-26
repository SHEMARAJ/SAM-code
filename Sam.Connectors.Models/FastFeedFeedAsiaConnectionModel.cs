namespace Sam.Connectors.Models;

[BrokerCode("Private7.Asia")]
public class FastFeedFeedAsiaConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "207.148.79.63";

	public const string DefaultName = "WPFast Sources | Linux Asia FIX";

	public const int DefaultPort = 13405;

	public const string DefaultBroker = "WPFast Sources | Linux Asia FIX";

	public FastFeedFeedAsiaConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "207.148.79.63";
		Name = "WPFast Sources | Linux Asia FIX";
		Port = 13405;
		Broker = "WPFast Sources | Linux Asia FIX";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux Asia FIX";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedAsiaConnectionModel());
	}
}
