using System;
using Westernpips.Private7;
using Yummy.Utils;

namespace Sam.Tabs.TradeTabs.TradeProcessor;

public class TradeOpportunityInformation
{
	public int SlotNo;

	public OrderSide Side;

	public DateTime OpenTime = DateTime.MinValue;

	public int OpenExecutionTimeMs;

	public int OpenSlippagePt;

	public string CloseReason;

	public DateTime CloseTime;

	public int CloseExecutionTimeMs;

	public int CloseSlippagePt;

	public int ProfitPt;

	private bool firstOpenOrder = true;

	private bool firstCloseOrder = true;

	public void Opened(int slotNo, OrderSide side)
	{
		SlotNo = slotNo;
		Side = side;
	}

	public void AddOpenOrder(DateTime openTime, int openExecutionTimeMs, int openSlippagePt)
	{
		if (firstOpenOrder)
		{
			OpenTime = openTime;
			OpenExecutionTimeMs = openExecutionTimeMs;
			OpenSlippagePt = openSlippagePt;
			firstOpenOrder = false;
			return;
		}
		if (openTime > OpenTime)
		{
			OpenTime = openTime;
		}
		if (openExecutionTimeMs > OpenExecutionTimeMs)
		{
			OpenExecutionTimeMs = openExecutionTimeMs;
		}
		OpenSlippagePt += openSlippagePt;
	}

	public void SetCloseReason(string reason)
	{
		CloseReason = reason ?? string.Empty;
	}

	public void AddCloseOrder(DateTime closeTime, int closeExecutionTimeMs, int closeSlippagePt)
	{
		if (firstCloseOrder)
		{
			CloseTime = closeTime;
			CloseExecutionTimeMs = closeExecutionTimeMs;
			CloseSlippagePt = closeSlippagePt;
			firstCloseOrder = false;
			return;
		}
		if (closeTime > CloseTime)
		{
			CloseTime = closeTime;
		}
		if (closeExecutionTimeMs > CloseExecutionTimeMs)
		{
			CloseExecutionTimeMs = closeExecutionTimeMs;
		}
		CloseSlippagePt += closeSlippagePt;
	}

	public void AddProfit(int profitPt)
	{
		ProfitPt += profitPt;
	}

	public byte[] GetTraceChunk()
	{
		VEncoder vEncoder = new VEncoder();
		vEncoder.Add(1001);
		vEncoder.Add(SlotNo);
		vEncoder.Add((int)Side);
		vEncoder.Add(OpenTime.Ticks);
		vEncoder.Add(OpenExecutionTimeMs);
		vEncoder.Add(OpenSlippagePt);
		vEncoder.Add(CloseTime.Ticks);
		vEncoder.Add(CloseExecutionTimeMs);
		vEncoder.Add(CloseSlippagePt);
		vEncoder.Add(CloseReason);
		vEncoder.Add(ProfitPt);
		return vEncoder.ToArray();
	}

	public static TradeOpportunityInformation FromTraceChunk(byte[] data)
	{
		VDecoder vDecoder = new VDecoder(data);
		vDecoder.ReadInt();
		return new TradeOpportunityInformation
		{
			SlotNo = vDecoder.ReadInt(),
			Side = (OrderSide)vDecoder.ReadInt(),
			OpenTime = new DateTime(vDecoder.ReadInt64()),
			OpenExecutionTimeMs = vDecoder.ReadInt(),
			OpenSlippagePt = vDecoder.ReadInt(),
			CloseTime = new DateTime(vDecoder.ReadInt64()),
			CloseExecutionTimeMs = vDecoder.ReadInt(),
			CloseSlippagePt = vDecoder.ReadInt(),
			CloseReason = vDecoder.ReadString(),
			ProfitPt = vDecoder.ReadInt()
		};
	}
}
