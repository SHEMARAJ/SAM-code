using System;
using System.Globalization;
using System.Windows.Data;
using Sam.Models;

namespace Sam.Converters;

public class PriceConverter : IMultiValueConverter
{
	public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			ProviderModel providerModel = values[0] as ProviderModel;
			decimal num = (decimal)values[1];
			if (num != 0m)
			{
				return providerModel.Parent.FormatPrice(num);
			}
		}
		catch
		{
		}
		return "";
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
