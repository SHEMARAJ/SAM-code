using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Sam.Models;

namespace Sam.Converters;

public class MinMaxBackConverter : IValueConverter
{
	public static Brush[] MyBrushes = new Brush[5]
	{
		new SolidColorBrush(Color.FromRgb(4, 82, 0)),
		new SolidColorBrush(Color.FromRgb(76, 179, 0)),
		new SolidColorBrush(Color.FromRgb(36, 36, 36)),
		new SolidColorBrush(Color.FromRgb(179, 0, 0)),
		new SolidColorBrush(Color.FromRgb(158, 179, 0))
	};

	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			ProviderModel providerModel = value as ProviderModel;
			if (providerModel.MaxMinState == ProviderMaxMinState.Max)
			{
				return Brushes.LightPink;
			}
			if (providerModel.MaxMinState == ProviderMaxMinState.Min)
			{
				return Brushes.LightGreen;
			}
			return MyBrushes[providerModel.ViewNumber % MyBrushes.Length];
		}
		catch
		{
		}
		return Brushes.DarkBlue;
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
