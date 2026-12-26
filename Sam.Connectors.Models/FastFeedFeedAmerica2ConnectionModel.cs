namespace Sam.Connectors.Models;

[BrokerCode("Private7.America2")]
public class FastFeedFeedAmerica2ConnectionModel : FastFeedBaseConnectionModel
{
	public const string DefaultHost = "66.23.204.178";

	public const string DefaultName = "WPFast Sources | Linux America Futures";

	public const int DefaultPort = 13406;

	public const string DefaultBroker = "WPFast Sources | Linux America Futures";

	public FastFeedFeedAmerica2ConnectionModel()
		: base(FastFeedConnectionType.TcpV4)
	{
		Host = "66.23.204.178";
		Name = "WPFast Sources | Linux America Futures";
		Port = 13406;
		Broker = "WPFast Sources | Linux America Futures";
	}

	public override string UIShortName()
	{
		return "WPFast Sources | Linux America Futures";
	}

	public override FastFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new FastFeedFeedAmerica2ConnectionModel());
	}
}
