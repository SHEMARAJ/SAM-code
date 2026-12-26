using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using Westernpips.Shared.Helpers;
using Sam.Helpers;
using Sam.Models;
using Sam.Services;

namespace Sam;

public partial class OptionsControl : UserControl, IComponentConnector
{
	public OptionsControl()
	{
		InitializeComponent();
		if (string.IsNullOrEmpty(State.OptionsConfig.WPFeed.Login) && !string.IsNullOrEmpty(Global.Login))
		{
			State.OptionsConfig.WPFeed.Login = Global.Login;
		}
		DataContext = State.OptionsConfig;
	}

	private void UserControl_Loaded(object sender, RoutedEventArgs e)
	{
		eaVersion.Text = "Version: " + Global.VersionEA;
	}

	private void BuInstallMT4_Click(object sender, RoutedEventArgs e)
	{
		ExpertInstaller expertInstaller = new ExpertInstaller(MetatraderInstance.MetatraderVersion.Version4);
		expertInstaller.Owner = Application.Current.MainWindow;
		expertInstaller.ShowDialog();
	}

	private void BuInstallMT5_Click(object sender, RoutedEventArgs e)
	{
		ExpertInstaller expertInstaller = new ExpertInstaller(MetatraderInstance.MetatraderVersion.Version5);
		expertInstaller.Owner = Application.Current.MainWindow;
		expertInstaller.ShowDialog();
	}

	private void BuTestSmtp_Click(object sender, RoutedEventArgs e)
	{
		SmtpOptionsModel smtp = State.OptionsConfig.Smtp;
		if (string.IsNullOrWhiteSpace(smtp.Server) || string.IsNullOrWhiteSpace(smtp.Port.ToString()) || string.IsNullOrWhiteSpace(smtp.Sender) || string.IsNullOrWhiteSpace(smtp.Password))
		{
			MessageWindow.Show(Global.LanguageKey("locSMTPMessageError"), MessageWindowType.Error);
			return;
		}
		string text = "Test message with settings:\r\n";
		text = text + "Server: " + smtp.Server + "\r\n";
		text = text + "Port: " + smtp.Port + "\r\n";
		text = text + "Sender: " + smtp.Sender + "\r\n";
		text = text + "Password: " + smtp.Password + "\r\n";
		text = text + "SSL: " + smtp.SSL + "\r\n";
		EMailSender.Push("Westernpips Private 7", text, smtp.Clone()).ConfigureAwait(continueOnCapturedContext: true);
		MessageWindow.Show(Global.LanguageKey("locSMTPSent"), MessageWindowType.Information);
	}

	private void UserControl_Unloaded(object sender, RoutedEventArgs e)
	{
		if (State.OptionsConfig != null)
		{
			State.OptionsConfig.Save();
		}
	}

	private void TelegramLink_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		if (!(sender is TextBlock { Name: var name }))
		{
			return;
		}
		string text;
		if (name == "Channel")
		{
			text = Global.TelegramOfficialChannel;
		}
		else
		{
			text = ((!(name == "FaqGroup")) ? string.Empty : Global.TelegramFAQGroup);
		}
		string text2 = text;
		if (string.IsNullOrEmpty(text2))
		{
			return;
		}
		try
		{
			ProcessHelper.OpenBrowser(text2);
		}
		catch
		{
		}
	}}
