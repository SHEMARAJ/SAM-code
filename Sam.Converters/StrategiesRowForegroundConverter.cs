using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Sam.Converters;

public class StrategiesRowForegroundConverter : IValueConverter
{
	private static readonly SolidColorBrush standardBrush = new SolidColorBrush(Color.FromRgb(0, 35, 68));

	private static readonly SolidColorBrush notStartedBrush = new SolidColorBrush(Color.FromRgb(160, 160, 160));

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		if (value is bool)
		{
			if (!(bool)value)
			{
				return notStartedBrush;
			}
			return standardBrush;
		}
		return standardBrush;
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
