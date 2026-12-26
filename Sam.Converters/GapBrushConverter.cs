using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Sam.Converters;

public class GapBrushConverter : IValueConverter
{
	private static readonly SolidColorBrush greenBrush = new SolidColorBrush(Color.FromRgb(133, 158, 1));

	private static readonly SolidColorBrush redBrush = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 58, 0));

	private static readonly SolidColorBrush blueBrush = new SolidColorBrush(Color.FromRgb(0, 35, 68));

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		bool flag = false;
		bool flag2 = false;
		try
		{
			double num = (double)value;
			flag = num > 0.0;
			flag2 = num < 0.0;
		}
		catch
		{
		}
		try
		{
			decimal num2 = (decimal)value;
			flag = num2 > 0m;
			flag2 = num2 < 0m;
		}
		catch
		{
		}
		if (flag)
		{
			return greenBrush;
		}
		if (flag2)
		{
			return redBrush;
		}
		return blueBrush;
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
