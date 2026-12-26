namespace Sam.Connectors;

public class ConnectorRefs
{
	public object Sync = new object();

	public IConnector Connector { get; set; }

	public int RefsCounter { get; set; }
}
