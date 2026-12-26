using System;
using System.Globalization;
using System.Windows.Data;
using Sam.Models;

namespace Sam.Converters;

public class TradingSchedulerConverter : IMultiValueConverter
{
	public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
	{
		if (values != null && values.Length == 4 && values[1] is bool flag && values[0] is string text && values[2] is SchedulerAction value && values[3] is SchedulerStrategyState value2)
		{
			return (flag ? (text + " => autostart") : text) + (flag ? $" [{value} {value2}]" : $" [{value}]");
		}
		return "none";
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
