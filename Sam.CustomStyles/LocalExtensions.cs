using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Sam.CustomStyles;

public static class LocalExtensions
{
	public static void ForWindowFromChild(this object childDependencyObject, Action<Window> action)
	{
		DependencyObject val = (DependencyObject)((childDependencyObject is DependencyObject) ? childDependencyObject : null);
		while (val != null)
		{
			val = VisualTreeHelper.GetParent(val);
			if (val is Window)
			{
				action(val as Window);
				break;
			}
		}
	}

	public static void ForWindowFromTemplate(this object templateFrameworkElement, Action<Window> action)
	{
		if (((FrameworkElement)templateFrameworkElement).TemplatedParent is Window obj)
		{
			action(obj);
		}
	}

	public static nint GetWindowHandle(this Window window)
	{
		return new WindowInteropHelper(window).Handle;
	}
}
