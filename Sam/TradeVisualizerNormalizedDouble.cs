using System.Globalization;

namespace Sam;

public class TradeVisualizerNormalizedDouble(double value, string format)
{
	public string Format { get; set; } = format;

	public double Value { get; set; } = value;

	public string VisibleValue { get; set; } = value.ToString(format, CultureInfo.InvariantCulture);

	public override string ToString()
	{
		return VisibleValue;
	}
}
