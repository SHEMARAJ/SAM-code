using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Converters;

public class DateTimeConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			DateTime dateTime = (DateTime)value;
			if (dateTime.Year >= 1900)
			{
				return dateTime.ToString("HH:mm:ss.ffffff");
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
