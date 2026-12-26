using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Markup;

namespace Sam.CustomStyles;

public partial class CustomWindowStyle : ResourceDictionary, IComponentConnector, IStyleConnector
{
	private void WindowLoaded(object sender, RoutedEventArgs e)
	{
		((Window)sender).StateChanged += WindowStateChanged;
	}

	private void WindowStateChanged(object sender, EventArgs e)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		Window window = (Window)sender;
		nint windowHandle = window.GetWindowHandle();
		Border border = (Border)window.Template.FindName("PART_Container", window);
		if (window.WindowState == WindowState.Maximized)
		{
			if (Screen.FromHandle(windowHandle).Primary)
			{
				Rect workArea = SystemParameters.WorkArea;
				double left = workArea.Left + 7.0;
				workArea = SystemParameters.WorkArea;
				double top = workArea.Top + 7.0;
				double primaryScreenWidth = SystemParameters.PrimaryScreenWidth;
				workArea = SystemParameters.WorkArea;
				double right = primaryScreenWidth - workArea.Right + 7.0;
				double primaryScreenHeight = SystemParameters.PrimaryScreenHeight;
				workArea = SystemParameters.WorkArea;
				border.Padding = new Thickness(left, top, right, primaryScreenHeight - workArea.Bottom + 5.0);
			}
		}
		else
		{
			border.Padding = new Thickness(7.0, 7.0, 7.0, 5.0);
		}
	}

	private void CloseButtonClick(object sender, RoutedEventArgs e)
	{
		sender.ForWindowFromTemplate((Window w) =>
		{
			SystemCommands.CloseWindow(w);
		});
	}

	private void MinButtonClick(object sender, RoutedEventArgs e)
	{
		sender.ForWindowFromTemplate((Window w) =>
		{
			SystemCommands.MinimizeWindow(w);
		});
	}

	private void MaxButtonClick(object sender, RoutedEventArgs e)
	{
		sender.ForWindowFromTemplate((Window w) =>
		{
			if (w.WindowState == WindowState.Maximized)
			{
				SystemCommands.RestoreWindow(w);
			}
			else
			{
				SystemCommands.MaximizeWindow(w);
			}
		});
	}
}
