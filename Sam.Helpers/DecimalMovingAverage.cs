namespace Sam.Helpers;

public class DecimalMovingAverage
{
	private readonly decimal[] buffer;

	private int pos;

	private bool filled;

	private decimal sum;

	public decimal Output;

	public DecimalMovingAverage(int period)
	{
		if (period < 1)
		{
			period = 1;
		}
		buffer = new decimal[period];
	}

	public decimal Process(decimal value)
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
			Output = sum / (decimal)buffer.Length;
		}
		else
		{
			Output = sum / (decimal)pos;
		}
		return Output;
	}
}
