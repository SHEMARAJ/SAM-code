namespace Sam.Connectors.Models;

[BrokerCode("Private7.Remote")]
[ConnectionEditor(null)]
public class RemoteConnectionModel : ConnectionModelBase
{
	public override string UIShortName()
	{
		return "Remote";
	}
}
