using System;
using Westernpips.Private7;
using Yummy.Utils;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public class TradeOrderInformation
{
	public string Id;

	public int ConnectorNo;

	public int SlotNo;

	public OrderSide Side;

	public double Volume;

	public double OpenPrice;

	public DateTime OpenTime;

	public int OpenExecutionTimeMs;

	public int OpenPendingExecutionTimeMs;

	public int OpenSlippagePt;

	public int OpenGapPt;

	public OrderReason OpenReason;

	public double ClosePrice;

	public DateTime CloseTime;

	public int CloseExecutionTimeMs;

	public int ClosePendingExecutionTimeMs;

	public int CloseSlippagePt;

	public int CloseGapPt;

	public OrderReason CloseReason;

	public int ProfitPt;

	public double ProfitPtNormalized;

	public double ProfitMoney;

	public static int CalculateProfitPt(OrderSide side, double openPrice, double bid, double ask, double pointInv)
	{
		return (int)Math.Round(((side == OrderSide.Buy) ? (bid - openPrice) : (openPrice - ask)) * pointInv, 0);
	}

	public static double CalculateProfitMoney(OrderSide side, double openPrice, double bid, double ask, double volume, double contractSize)
	{
		return ((side == OrderSide.Buy) ? (bid - openPrice) : (openPrice - ask)) * volume * contractSize;
	}

	public void CalculateProfitPt(double bid, double ask, double pointInv, double normalizationCoefficient)
	{
		ProfitPt = CalculateProfitPt(Side, OpenPrice, bid, ask, pointInv);
		ProfitPtNormalized = normalizationCoefficient * (double)ProfitPt;
	}

	public void CalculateProfitMoney(double bid, double ask, double contractSize)
	{
		ProfitMoney = CalculateProfitMoney(Side, OpenPrice, bid, ask, Volume, contractSize);
	}

	public int DurationMs(DateTime currentTime)
	{
		if (!(currentTime > OpenTime))
		{
			return 0;
		}
		return (int)(currentTime - OpenTime).TotalMilliseconds;
	}

	public byte[] GetTraceChunk()
	{
		VEncoder vEncoder = new VEncoder();
		vEncoder.Add(1002);
		vEncoder.Add(Id);
		vEncoder.Add(ConnectorNo);
		vEncoder.Add(SlotNo);
		vEncoder.Add(OpenPrice);
		vEncoder.Add(OpenTime.Ticks);
		vEncoder.Add(OpenSlippagePt);
		vEncoder.Add(OpenExecutionTimeMs);
		vEncoder.Add((int)OpenReason);
		vEncoder.Add(ClosePrice);
		vEncoder.Add(CloseTime.Ticks);
		vEncoder.Add(CloseSlippagePt);
		vEncoder.Add(CloseExecutionTimeMs);
		vEncoder.Add((int)CloseReason);
		vEncoder.Add(ProfitPt);
		vEncoder.Add((int)Side);
		vEncoder.Add(Volume);
		vEncoder.Add(ProfitPtNormalized);
		return vEncoder.ToArray();
	}

	public static TradeOrderInformation FromTraceChunk(byte[] data)
	{
		VDecoder vDecoder = new VDecoder(data);
		int num = vDecoder.ReadInt();
		TradeOrderInformation tradeOrderInformation = new TradeOrderInformation
		{
			Id = vDecoder.ReadString(),
			ConnectorNo = vDecoder.ReadInt(),
			SlotNo = vDecoder.ReadInt(),
			OpenPrice = vDecoder.ReadDouble(),
			OpenTime = new DateTime(vDecoder.ReadInt64()),
			OpenSlippagePt = vDecoder.ReadInt(),
			OpenExecutionTimeMs = vDecoder.ReadInt()
		};
		if (num >= 1002)
		{
			tradeOrderInformation.OpenReason = (OrderReason)vDecoder.ReadInt();
		}
		tradeOrderInformation.ClosePrice = vDecoder.ReadDouble();
		tradeOrderInformation.CloseTime = new DateTime(vDecoder.ReadInt64());
		tradeOrderInformation.CloseSlippagePt = vDecoder.ReadInt();
		tradeOrderInformation.CloseExecutionTimeMs = vDecoder.ReadInt();
		if (num >= 1002)
		{
			tradeOrderInformation.CloseReason = (OrderReason)vDecoder.ReadInt();
		}
		tradeOrderInformation.ProfitPt = vDecoder.ReadInt();
		tradeOrderInformation.Side = (OrderSide)vDecoder.ReadInt();
		tradeOrderInformation.Volume = vDecoder.ReadDouble();
		if (num >= 1001)
		{
			tradeOrderInformation.ProfitPtNormalized = vDecoder.ReadDouble();
		}
		else
		{
			tradeOrderInformation.ProfitPtNormalized = tradeOrderInformation.ProfitPt;
		}
		return tradeOrderInformation;
	}
}
