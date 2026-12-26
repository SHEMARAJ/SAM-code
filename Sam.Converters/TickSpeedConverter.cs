using System;
using System.Globalization;
using System.Windows.Data;
using Sam.Models;

namespace Sam.Converters;

internal class TickSpeedConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			if (value is TpsCalculator tpsCalculator)
			{
				return tpsCalculator.ToString();
			}
		}
		catch
		{
		}
		return string.Empty;
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
