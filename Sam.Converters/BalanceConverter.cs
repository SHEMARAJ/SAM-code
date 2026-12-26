using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Converters;

public class BalanceConverter : IValueConverter
{
	public string Format { get; set; } = "F2";

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			decimal? num = (decimal?)value;
			if (num.HasValue)
			{
				return num.Value.ToString(Format, CultureInfo.InvariantCulture);
			}
		}
		catch
		{
		}
		return "";
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
