namespace Sam.Helpers;

public class DoubleRSI
{
	private readonly DoubleMovingAverage maUp;

	private readonly DoubleMovingAverage maDn;

	private double? prevInputValue;

	public double Output;

	public DoubleRSI(int period)
	{
		maUp = new DoubleMovingAverage(period);
		maDn = new DoubleMovingAverage(period);
		Output = 50.0;
	}

	public double Process(double value)
	{
		if (prevInputValue.HasValue)
		{
			double num = value - prevInputValue.Value;
			double value2 = ((num >= 0.0) ? num : 0.0);
			double value3 = ((num <= 0.0) ? (0.0 - num) : 0.0);
			double num2 = maUp.Process(value2);
			double num3 = maDn.Process(value3);
			if (num3 != 0.0)
			{
				Output = 100.0 - 100.0 / (1.0 + num2 / num3);
			}
			else if (num2 != 0.0)
			{
				Output = 100.0;
			}
			else
			{
				Output = 50.0;
			}
		}
		prevInputValue = value;
		return Output;
	}
}
