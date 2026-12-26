using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Converters;

internal class PingConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			double? num = value as double?;
			if (num.HasValue)
			{
				return "ping " + num.Value.ToString("F1", CultureInfo.InvariantCulture) + " ms";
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
