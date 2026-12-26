using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Media;
using Westernpips.Private7;
using Westernpips.WPF.Charts.Markets;
using Sam.Tabs.TradeTabs.TradeProcessor;

namespace Sam.Models.Algo;

public class AlgoTwoLegStandardChartSetters
{
	public ChartGroup.InternalChart PriceChart;

	public ChartGroup.InternalChart GapChart;

	public ChartGroup.InternalChart BasketChart;

	public ChartGroup.InternalChart ProfitChart;

	public ChartGroup.InternalChart TicksDelayChart;

	public ChartGroup.InternalChart QueueSizeChart;

	public int TicksDelayFlow;

	public int QueueSizeFlow;

	public int Bid1Flow;

	public int Ask1Flow;

	public int Bid2Flow;

	public int Ask2Flow;

	public int GapBuyFlow;

	public int GapSellFlow;

	public int LongBasketFlow;

	public int ShortBasketFlow;

	public int[] PositionsFlows;

	public int[] SignalsFlows;

	public int ProfitFlow;

	public int EquityFlow;

	public bool UseShiftedPrice1;

	[SupportedOSPlatform("windows")]
	public void Add(ITradeVisualizerDiagnosticsData[] data, TradeOrderInformation[] orders, TradeSignal[] tradeSignals)
	{
		if (data != null && data.Length != 0)
		{
			AlgoTwoLegStandardDiagnostics[] source = (from x in data
				select x as AlgoTwoLegStandardDiagnostics into x
				where x != null
				select x).ToArray();
			if (UseShiftedPrice1)
			{
				PriceChart.AddDoubleTimeValuesTo(Bid1Flow, (from x in source
					where x.ShiftedBid1 != 0.0
					select new DoubleTimeValue(x.ShiftedBid1, x.CurrentTime)).ToArray());
				PriceChart.AddDoubleTimeValuesTo(Ask1Flow, (from x in source
					where x.ShiftedAsk1 != 0.0
					select new DoubleTimeValue(x.ShiftedAsk1, x.CurrentTime)).ToArray());
			}
			else
			{
				PriceChart.AddDoubleTimeValuesTo(Bid1Flow, (from x in source
					where x.Bid1 != 0.0
					select new DoubleTimeValue(x.Bid1, x.CurrentTime)).ToArray());
				PriceChart.AddDoubleTimeValuesTo(Ask1Flow, (from x in source
					where x.Ask1 != 0.0
					select new DoubleTimeValue(x.Ask1, x.CurrentTime)).ToArray());
			}
			PriceChart.AddDoubleTimeValuesTo(Bid2Flow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.Bid2, x.CurrentTime)).ToArray());
			PriceChart.AddDoubleTimeValuesTo(Ask2Flow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.Ask2, x.CurrentTime)).ToArray());
			GapChart.AddDoubleTimeValuesTo(GapBuyFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.GapBuyPt, x.CurrentTime)).ToArray());
			GapChart.AddDoubleTimeValuesTo(GapSellFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.GapSellPt, x.CurrentTime)).ToArray());
			BasketChart.AddDoubleTimeValuesTo(LongBasketFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.LongBasketPt, x.CurrentTime)).ToArray());
			BasketChart.AddDoubleTimeValuesTo(ShortBasketFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.ShortBasketPt, x.CurrentTime)).ToArray());
			ProfitChart.AddDoubleTimeValuesTo(ProfitFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.SessionProfitPt, x.CurrentTime)).ToArray());
			ProfitChart.AddDoubleTimeValuesTo(EquityFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.SessionProfitPt + x.OrderProfitPt.Sum(), x.CurrentTime)).ToArray());
			TicksDelayChart.AddDoubleTimeValuesTo(TicksDelayFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.TicksDelayMs, x.CurrentTime)).ToArray());
			QueueSizeChart.AddDoubleTimeValuesTo(QueueSizeFlow, source.Select((AlgoTwoLegStandardDiagnostics x) => new DoubleTimeValue(x.QueueSize, x.CurrentTime)).ToArray());
		}
		if (orders != null && orders.Length != 0)
		{
			AddOrders(1, PriceChart);
			AddOrders(2, PriceChart);
		}
		if (tradeSignals != null && tradeSignals.Length != 0)
		{
			AddSignals(1, PriceChart);
			AddSignals(2, PriceChart);
		}
		void AddOrders(int connectorNo, ChartGroup.InternalChart chart)
		{
			List<Position> list = new List<Position>();
			for (int i = 0; i < orders.Length; i++)
			{
				if (orders[i].ConnectorNo == connectorNo)
				{
					list.Add(new Position
					{
						EntryDate = orders[i].OpenTime,
						EntryPrice = orders[i].OpenPrice,
						ExitDate = orders[i].CloseTime,
						ExitPrice = orders[i].ClosePrice,
						PositionType = ((orders[i].Side != OrderSide.Buy) ? PositionType.Short : PositionType.Long),
						Profit = orders[i].ProfitPt,
						Volume = orders[i].Volume
					});
				}
			}
			if (list.Count > 0)
			{
				chart.AddPositionsTo(PositionsFlows[connectorNo - 1], list);
			}
		}
		void AddSignals(int connectorNo, ChartGroup.InternalChart chart)
		{
			List<Circle> list = new List<Circle>();
			for (int i = 0; i < tradeSignals.Length; i++)
			{
				if (tradeSignals[i].ConnectorNo == connectorNo)
				{
					list.Add(new Circle
					{
						Date = tradeSignals[i].Time,
						Price = tradeSignals[i].Price,
						Fill = ((tradeSignals[i].Side == OrderSide.Buy) ? Colors.Green : Colors.Red)
					});
				}
			}
			if (list.Count > 0)
			{
				chart.AddCirclesTo(SignalsFlows[connectorNo - 1], list);
			}
		}
	}
}
