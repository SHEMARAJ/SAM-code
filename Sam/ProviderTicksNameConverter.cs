using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using Sam.Models;

namespace Sam;

public class ProviderTicksNameConverter : IMultiValueConverter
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
					string text = fileNameWithoutExtension.Substring(0, 15);
					return $"{text.Substring(0, 4)}.{text.Substring(4, 2)}.{text.Substring(6, 2)} {text.Substring(9, 2)}:{text.Substring(11, 2)}:{text.Substring(13, 2)}";
				}
			}
		}
		catch
		{
		}
		return string.Empty;
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
