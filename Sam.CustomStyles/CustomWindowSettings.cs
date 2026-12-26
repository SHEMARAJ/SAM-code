using System.Windows;
using System.Windows.Media;

namespace Sam.CustomStyles;

public class CustomWindowSettings : DependencyObject
{
	public static readonly DependencyProperty AllowMaximizeProperty = DependencyProperty.RegisterAttached("AllowMaximize", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)true));

	public static readonly DependencyProperty AllowMinimizeProperty = DependencyProperty.RegisterAttached("AllowMinimize", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)true));

	public static readonly DependencyProperty AllowResizeProperty = DependencyProperty.RegisterAttached("AllowResize", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)true));

	public static readonly DependencyProperty TitleHeightProperty = DependencyProperty.RegisterAttached("TitleHeight", typeof(double), typeof(CustomWindowSettings), new PropertyMetadata((object)32.0));

	public static readonly DependencyProperty StandardIconProperty = DependencyProperty.RegisterAttached("StandardIcon", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)true));

	public static readonly DependencyProperty StandardCaptionProperty = DependencyProperty.RegisterAttached("StandardCaption", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)true));

	public static readonly DependencyProperty UseCustomBackgroundProperty = DependencyProperty.RegisterAttached("UseCustomBackground", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)false));

	public static readonly DependencyProperty CustomBackgroundProperty = DependencyProperty.RegisterAttached("CustomBackground", typeof(Brush), typeof(CustomWindowSettings), new PropertyMetadata((object)new SolidColorBrush(Colors.Red)));

	public static readonly DependencyProperty UseImageBackgroundProperty = DependencyProperty.RegisterAttached("UseImageBackground", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)false));

	public static readonly DependencyProperty ImageBackgroundProperty = DependencyProperty.RegisterAttached("ImageBackground", typeof(Brush), typeof(CustomWindowSettings), new PropertyMetadata((object)new SolidColorBrush(Colors.Red)));

	public static readonly DependencyProperty UseTitleColorProperty = DependencyProperty.RegisterAttached("UseTitleColor", typeof(bool), typeof(CustomWindowSettings), new PropertyMetadata((object)false));

	public static readonly DependencyProperty TitleColorProperty = DependencyProperty.RegisterAttached("TitleColor", typeof(Brush), typeof(CustomWindowSettings), new PropertyMetadata((object)new SolidColorBrush(Colors.White)));

	public static void SetAllowMaximize(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(AllowMaximizeProperty, (object)value);
	}

	public static bool GetAllowMaximize(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(AllowMaximizeProperty);
	}

	public static void SetAllowMinimize(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(AllowMinimizeProperty, (object)value);
	}

	public static bool GetAllowMinimize(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(AllowMinimizeProperty);
	}

	public static void SetAllowResize(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(AllowResizeProperty, (object)value);
	}

	public static bool GetAllowResize(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(AllowResizeProperty);
	}

	public static void SetTitleHeight(UIElement element, double value)
	{
		((DependencyObject)element).SetValue(TitleHeightProperty, (object)value);
	}

	public static double GetTitleHeight(UIElement element)
	{
		return (double)((DependencyObject)element).GetValue(TitleHeightProperty);
	}

	public static void SetStandardIcon(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(StandardIconProperty, (object)value);
	}

	public static bool GetStandardIcon(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(StandardIconProperty);
	}

	public static void SetStandardCaption(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(StandardCaptionProperty, (object)value);
	}

	public static bool GetStandardCaption(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(StandardCaptionProperty);
	}

	public static void SetUseCustomBackground(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(UseCustomBackgroundProperty, (object)value);
	}

	public static bool GetUseCustomBackground(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(UseCustomBackgroundProperty);
	}

	public static void SetCustomBackground(UIElement element, Brush value)
	{
		((DependencyObject)element).SetValue(CustomBackgroundProperty, (object)value);
	}

	public static Brush GetCustomBackground(UIElement element)
	{
		return ((DependencyObject)element).GetValue(CustomBackgroundProperty) as Brush;
	}

	public static void SetUseImageBackground(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(UseImageBackgroundProperty, (object)value);
	}

	public static bool GetUseImageBackground(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(UseImageBackgroundProperty);
	}

	public static void SetImageBackground(UIElement element, Brush value)
	{
		((DependencyObject)element).SetValue(ImageBackgroundProperty, (object)value);
	}

	public static Brush GetImageBackground(UIElement element)
	{
		return ((DependencyObject)element).GetValue(ImageBackgroundProperty) as Brush;
	}

	public static void SetUseTitleColor(UIElement element, bool value)
	{
		((DependencyObject)element).SetValue(UseTitleColorProperty, (object)value);
	}

	public static bool GetUseTitleColor(UIElement element)
	{
		return (bool)((DependencyObject)element).GetValue(UseTitleColorProperty);
	}

	public static void SetTitleColor(UIElement element, Brush value)
	{
		((DependencyObject)element).SetValue(TitleColorProperty, (object)value);
	}

	public static Brush GetTitleColor(UIElement element)
	{
		return ((DependencyObject)element).GetValue(TitleColorProperty) as Brush;
	}

	static CustomWindowSettings()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Expected Obj, but got Unknown
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Expected Obj, but got Unknown
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Expected Obj, but got Unknown
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Expected Obj, but got Unknown
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Expected Obj, but got Unknown
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Expected Obj, but got Unknown
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Expected Obj, but got Unknown
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Expected Obj, but got Unknown
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Expected Obj, but got Unknown
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Expected Obj, but got Unknown
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Expected Obj, but got Unknown
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Expected Obj, but got Unknown
	}
}
