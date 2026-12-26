using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Controls;

public class DiagnosticsValueConverter : IMultiValueConverter
{
	public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
	{
		if (values[1] is string text && values[0] is IFormattable formattable && !string.IsNullOrEmpty(text))
		{
			return formattable.ToString(text, CultureInfo.InvariantCulture);
		}
		if (values[0] != null)
		{
			return values[0].ToString();
		}
		return "";
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
