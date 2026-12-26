namespace Sam.Helpers;

public class DoubleMovingAverage
{
	private readonly double[] buffer;

	private int pos;

	private bool filled;

	private double sum;

	public double Output;

	public DoubleMovingAverage(int period)
	{
		if (period < 1)
		{
			period = 1;
		}
		buffer = new double[period];
	}

	public double Process(double value)
	{
		sum += value - buffer[pos];
		buffer[pos++] = value;
		if (pos == buffer.Length)
		{
			pos = 0;
			filled = true;
		}
		if (filled)
		{
			Output = sum / (double)buffer.Length;
		}
		else
		{
			Output = sum / (double)pos;
		}
		return Output;
	}
}
