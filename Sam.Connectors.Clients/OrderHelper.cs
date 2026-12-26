using System;
using System.Threading;
using Com.Lmax.Api.Order;

namespace Sam.Connectors.Clients;

public static class OrderHelper
{
	private static int nextInstructionId = new Random().Next();

	public static OrderState GetStateForOrder(Order order)
	{
		if (order.CancelledQuantity == 0m && order.FilledQuantity == 0m && order.Quantity != 0m)
		{
			return OrderState.Working;
		}
		if (order.FilledQuantity != 0m)
		{
			return OrderState.Filled;
		}
		return OrderState.Unknown;
	}

	public static string NextInstructionId()
	{
		return Interlocked.Increment(ref nextInstructionId).ToString();
	}
}
