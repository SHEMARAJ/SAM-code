using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sam;

public class TradeVisualizerOrdersSummary
{
	private readonly TradeVisualizerOrderSummary total = new TradeVisualizerOrderSummary
	{
		Name = "Total",
		ConnectorNo = -1
	};

	private readonly Dictionary<int, TradeVisualizerOrderSummary> connectors = new Dictionary<int, TradeVisualizerOrderSummary>();

	public ObservableCollection<TradeVisualizerOrderSummary> List { get; } = new ObservableCollection<TradeVisualizerOrderSummary>();

	public TradeVisualizerOrdersSummary()
	{
		List.Add(total);
	}

	public void AddOrder(TradeVisualizerOrder order)
	{
		total.AddOrder(order);
		if (connectors.TryGetValue(order.ConnectorNo, out var value))
		{
			value.AddOrder(order);
			return;
		}
		value = new TradeVisualizerOrderSummary
		{
			Name = $"Connector {order.ConnectorNo}",
			ConnectorNo = order.ConnectorNo
		};
		value.AddOrder(order);
		connectors[order.ConnectorNo] = value;
		int i;
		for (i = 0; i < List.Count && List[i].ConnectorNo < order.ConnectorNo; i++)
		{
		}
		List.Insert(i, value);
	}
}
