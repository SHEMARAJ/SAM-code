using System.Collections.Generic;
using Westernpips.Private7;

namespace Sam.Connectors;

public class OrdersStatistic
{
	public List<OrderInformation> Orders { get; set; }

	public decimal Profit { get; set; }

	public decimal Volume { get; set; }

	public int OrdersCount { get; set; }

	public int BuysCount { get; set; }

	public int SellsCount { get; set; }

	public OrderInformation OrderBuy { get; set; }

	public OrderInformation OrderSell { get; set; }

	public decimal BuyProfit { get; set; }

	public decimal SellProfit { get; set; }

	public OrdersStatistic(List<OrderInformation> orders, decimal bid, decimal ask)
	{
		Orders = orders;
		OrdersCount = orders.Count;
		foreach (OrderInformation order in orders)
		{
			if (order.Side == OrderSide.Buy)
			{
				BuyProfit += bid - order.OpenPrice;
				Profit += bid - order.OpenPrice;
				Volume += order.Volume;
				OrderBuy = order;
				BuysCount++;
			}
			else
			{
				SellProfit += order.OpenPrice - ask;
				Profit += order.OpenPrice - ask;
				Volume -= order.Volume;
				OrderSell = order;
				SellsCount++;
			}
		}
		if (OrdersCount > 1)
		{
			Profit /= (decimal)orders.Count;
		}
	}
}
