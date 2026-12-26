using System;
using System.Globalization;
using System.Windows.Data;

namespace Sam.Converters;

public class DecimalConverter : IValueConverter
{
	public string Format { get; set; } = "F2";

	public bool RemoveTrailingZeros { get; set; }

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			string text = ((decimal)value).ToString(Format, CultureInfo.InvariantCulture);
			if (RemoveTrailingZeros && text.Contains("."))
			{
				text = text.TrimEnd('0').TrimEnd('.');
			}
			return text;
		}
		catch
		{
		}
		return "0";
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
