using System;
using Westernpips.Private7;
using Yummy.Utils;

namespace Sam;

public class TradeSignal
{
	public int ConnectorNo;

	public double Price;

	public DateTime Time;

	public OrderSide Side;

	public byte[] GetTraceChunk()
	{
		VEncoder vEncoder = new VEncoder();
		vEncoder.Add(1000);
		vEncoder.Add(ConnectorNo);
		vEncoder.Add((int)Side);
		vEncoder.Add(Price);
		vEncoder.Add(Time.Ticks);
		return vEncoder.ToArray();
	}

	public static TradeSignal FromTraceChunk(byte[] data)
	{
		VDecoder vDecoder = new VDecoder(data);
		vDecoder.ReadInt();
		return new TradeSignal
		{
			ConnectorNo = vDecoder.ReadInt(),
			Side = (OrderSide)vDecoder.ReadInt(),
			Price = vDecoder.ReadDouble(),
			Time = new DateTime(vDecoder.ReadInt64())
		};
	}
}
