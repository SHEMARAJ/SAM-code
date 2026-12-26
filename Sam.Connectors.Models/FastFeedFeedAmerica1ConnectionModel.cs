namespace Sam.Connectors.Models;

[BrokerCode("Private7.America1")]
public class FastFeedFeedAmerica1ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "66.23.204.178";

	public const string DefaultName = "WPFast Sources | Linux America FIX";

	public const int DefaultPort = 13407;

	public const string DefaultBroker = "WPFast Sources | Linux America FIX";

	public FastFeedFeedAmerica1ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "66.23.204.178";
		Name = "WPFast Sources | Linux America FIX";
		Port = 13407;
		Broker = "WPFast Sources | Linux America FIX";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux America FIX";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedAmerica1ConnectionModel());
	}
}
