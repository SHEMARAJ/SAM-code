using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using Sam.Models;

namespace Sam;

public class ProviderTicksNameVisibilityConverter : IMultiValueConverter
{
	public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			if (values.Length == 2 && values[0] is string path && values[1] is ProviderMode providerMode && providerMode == ProviderMode.TicksFile)
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
				if (fileNameWithoutExtension != null && fileNameWithoutExtension.Length > 15)
				{
					return Visibility.Visible;
				}
			}
		}
		catch
		{
		}
		return Visibility.Collapsed;
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
