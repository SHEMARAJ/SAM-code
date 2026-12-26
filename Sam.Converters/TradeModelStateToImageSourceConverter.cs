using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Sam.Converters;

public class TradeModelStateToImageSourceConverter : IMultiValueConverter
{
	private static readonly Uri blueUri = new Uri("pack://application:,,,/Sam;component/Resources/Images/blue-orb2.png");

	private static readonly Uri redUri = new Uri("pack://application:,,,/Sam;component/Resources/Images/red-orb2.png");

	private static readonly Uri greenUri = new Uri("pack://application:,,,/Sam;component/Resources/Images/green-orb2.png");

	public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
	{
		try
		{
			if (values[0] is bool flag && values[1] is bool flag2 && flag)
			{
				if (flag2)
				{
					return new BitmapImage(greenUri);
				}
				return new BitmapImage(redUri);
			}
		}
		catch
		{
		}
		return new BitmapImage(blueUri);
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
