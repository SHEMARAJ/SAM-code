using System.Windows;

namespace Sam.Controls;

public static class CachedTabHelper
{
	public static readonly DependencyProperty IsCachedProperty = DependencyProperty.RegisterAttached("IsCached", typeof(bool), typeof(CachedTabHelper), new PropertyMetadata((object)false));

	public static bool GetIsCached(DependencyObject obj)
	{
		return (bool)obj.GetValue(IsCachedProperty);
	}

	public static void SetIsCached(DependencyObject obj, bool value)
	{
		obj.SetValue(IsCachedProperty, (object)value);
	}

	static CachedTabHelper()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Expected Obj, but got Unknown
	}
}
