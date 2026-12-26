using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Sam.Services;

namespace Sam;

public partial class MessageWindow : Window, IComponentConnector
{
	private readonly string msg;

	private readonly MessageWindowType messageWindowType;

	public MessageWindow(string message, MessageWindowType windowType)
	{
		InitializeComponent();
		msg = message;
		messageWindowType = windowType;
	}

	public static bool? Show(string message, MessageWindowType windowType)
	{
		MessageWindow window = new MessageWindow(message, windowType)
		{
			Topmost = true,
			WindowStartupLocation = WindowStartupLocation.CenterScreen
		};
		window.SourceInitialized += (object? s, EventArgs e) =>
		{
			window.Activate();
		};
		return window.ShowDialog();
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		title1.Text = ((messageWindowType == MessageWindowType.Error) ? Global.LanguageKey("locMessageError") : Global.LanguageKey("locMessageInformation"));
		if (messageWindowType == MessageWindowType.Question)
		{
			title1.Text = Global.LanguageKey("locMessageQuestion");
		}
		else
		{
			buOk.IsCancel = true;
			buCancel.IsCancel = false;
			buCancel.Visibility = Visibility.Collapsed;
		}
		title1.Foreground = new SolidColorBrush((messageWindowType == MessageWindowType.Error) ? Colors.Pink : Color.FromRgb(253, 234, 55));
		message.Text = msg;
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
	}

	private void BuOk_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = true;
	}

	private void BuCancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}

	private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		Clipboard.SetText(msg);
	}}
