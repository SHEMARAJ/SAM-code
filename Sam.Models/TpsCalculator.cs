using System;
using System.Globalization;
using System.Text;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class TpsCalculator : BaseModel
{
	private long ticksCounter;

	private DateTime? startTime;

	private double? _Tps;

	private double? _MaxTps;

	public double? Tps
	{
		get
		{
			return _Tps;
		}
		set
		{
			if (_Tps != value)
			{
				_Tps = value;
				OnPropertyChanged("Tps");
			}
		}
	}

	public double? MaxTps
	{
		get
		{
			return _MaxTps;
		}
		set
		{
			if (_MaxTps != value)
			{
				_MaxTps = value;
				OnPropertyChanged("MaxTps");
			}
		}
	}

	public void Reset()
	{
		startTime = null;
		ticksCounter = 0L;
		Tps = null;
		MaxTps = null;
	}

	public void Process()
	{
		if (!startTime.HasValue)
		{
			ticksCounter = 0L;
			startTime = DateTime.UtcNow;
			Tps = null;
			MaxTps = null;
			return;
		}
		ticksCounter++;
		double totalSeconds = (DateTime.UtcNow - startTime.Value).TotalSeconds;
		if (totalSeconds >= 3.0)
		{
			Tps = (double)ticksCounter / totalSeconds;
			ticksCounter = 0L;
			startTime = DateTime.UtcNow;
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

	public override string ToString()
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (_Tps.HasValue)
		{
			stringBuilder.Append("TPS: " + _Tps.Value.ToString("F1", CultureInfo.InvariantCulture));
		}
		if (_MaxTps.HasValue)
		{
			stringBuilder.Append(" | MAX: " + _MaxTps.Value.ToString("F1", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	public string ToDebugString()
	{
		if (_Tps.HasValue)
		{
			return _Tps.Value.ToString("F1", CultureInfo.InvariantCulture);
		}
		return "0";
	}

	public bool IsAbove(decimal threshold)
	{
		if (threshold == 0.0m)
		{
			return true;
		}
		if (!_Tps.HasValue)
		{
			return false;
		}
		return _Tps.Value >= (double)threshold;
	}
}
