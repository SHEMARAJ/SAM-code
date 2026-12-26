using System;
using System.Collections.Generic;

namespace Sam.Helpers;

public class TpsCalculator
{
	private enum TpsCalculatorCommandType
	{
		Tick,
		Heartbeat
	}

	private class TpsCalculatorCommand
	{
		public TpsCalculatorCommandType Type { get; }

		public DateTime Time { get; }

		public TpsCalculatorCommand(TpsCalculatorCommandType type, DateTime time)
		{
			Type = type;
			Time = time;
		}
	}

	private readonly double periodInSeconds;

	private readonly Queue<TpsCalculatorCommand> queue = new Queue<TpsCalculatorCommand>();

	private long ticksCount;

	public double? Tps { get; private set; }

	public double? MaxTps { get; private set; }

	public TpsCalculator(double periodInSeconds)
	{
		this.periodInSeconds = periodInSeconds;
	}

	public void Tick(DateTime time)
	{
		ticksCount++;
		queue.Enqueue(new TpsCalculatorCommand(TpsCalculatorCommandType.Tick, time));
		Process(time);
	}

	public void Heartbeat(DateTime time)
	{
		queue.Enqueue(new TpsCalculatorCommand(TpsCalculatorCommandType.Heartbeat, time));
		Process(time);
	}

	protected void Process(DateTime time)
	{
		TpsCalculatorCommand tpsCalculatorCommand = null;
		while (queue.Count > 1 && (time - queue.Peek().Time).TotalSeconds >= periodInSeconds)
		{
			tpsCalculatorCommand = queue.Dequeue();
			if (tpsCalculatorCommand != null && tpsCalculatorCommand.Type == TpsCalculatorCommandType.Tick)
			{
				ticksCount--;
			}
		}
		if (tpsCalculatorCommand != null)
		{
			double totalSeconds = (time - tpsCalculatorCommand.Time).TotalSeconds;
			if (tpsCalculatorCommand.Type == TpsCalculatorCommandType.Tick)
			{
				Tps = (double)(ticksCount + 1) / totalSeconds;
			}
			else
			{
				Tps = (double)ticksCount / totalSeconds;
			}
			if (!MaxTps.HasValue)
			{
				MaxTps = Tps;
			}
			else if (Tps.Value > MaxTps.Value)
			{
				MaxTps = Tps;
			}
		}
	}
}
