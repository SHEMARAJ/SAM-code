using System.Collections.Generic;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class ProxyConnector : ConnectorBase
{
	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		return new List<OrderInformation>();
	}

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		return new OrderOpenResult
		{
			Error = "Not implemented"
		};
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not implemented"
		};
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		return new OrderCloseResult
		{
			Error = "Not implemented"
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}

	public override void Start()
	{
	}

	public override void Stop(bool wait)
	{
	}

	public override void Subscribe(string symbol, string id)
	{
	}

	public override void Unsubscribe(string symbol, string id)
	{
	}
}
