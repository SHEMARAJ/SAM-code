using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Converters;

public class BooleanConverter : IValueConverter
{
	public bool Inverse { get; set; }

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			bool flag = (bool)value;
			return Inverse ? (!flag) : flag;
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
