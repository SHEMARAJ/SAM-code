using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Converters;

public class BooleanFromObjectConverter : IValueConverter
{
	public bool Inverse { get; set; }

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			return Inverse ? (value == null) : (value != null);
		}
		catch
		{
		}
		return false;
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
