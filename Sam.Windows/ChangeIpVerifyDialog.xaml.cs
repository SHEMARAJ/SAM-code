using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using Sam.Services;

namespace Sam.Windows;

public partial class ChangeIpVerifyDialog : Window, IComponentConnector
{
	private static readonly Regex DigitsOnlyRegex = new Regex("^[0-9]+$", RegexOptions.Compiled);

	public string EnteredCode { get; private set; } = string.Empty;

	public ChangeIpVerifyDialog()
	{
		InitializeComponent();
	}

	private async void Window_Loaded(object sender, RoutedEventArgs e)
	{
		await SendCodeEmailAsync();
		await StartResendCooldownAsync(5);
	}

	private void Cancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
		Close();
	}

	private async void Confirm_Click(object sender, RoutedEventArgs e)
	{
		Button verifyButton = sender as Button;
		if (verifyButton != null)
		{
			verifyButton.IsEnabled = false;
			int seconds = 5;
			DispatcherTimer timer = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1L)
			};
			timer.Tick += (object? s, EventArgs args) =>
			{
				seconds--;
				if (seconds <= 0)
				{
					try
					{
						verifyButton.IsEnabled = true;
					}
					catch
					{
					}
					timer.Stop();
				}
			};
			timer.Start();
		}
		EnteredCode = CodeTextBox.Text?.Trim() ?? string.Empty;
		if (EnteredCode.Length < 4)
		{
			MessageWindow messageWindow = new MessageWindow("Please enter the 4-digit code.", MessageWindowType.Error);
			messageWindow.Owner = this;
			messageWindow.ShowDialog();
			return;
		}
		try
		{
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			string serverWesternPips = Global.ServerWesternPips;
			int port = ((commandLineArgs.Length > 2 && int.TryParse(commandLineArgs[2], out var result)) ? result : 9025);
			using TcpClient client = new TcpClient();
			await client.ConnectAsync(serverWesternPips, port);
			await using NetworkStream networkStream = client.GetStream();
			using (StreamReader reader = new StreamReader(networkStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: true, -1, leaveOpen: true))
			{
				using StreamWriter writer = new StreamWriter(networkStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), -1, leaveOpen: true)
				{
					AutoFlush = true
				};
				try
				{
					string.IsNullOrEmpty(await reader.ReadLineAsync());
				}
				catch
				{
				}
				string value = Global.Login + "|" + EnteredCode;
				await writer.WriteLineAsync(value);
				string text = await reader.ReadLineAsync();
				if (!IsVisible)
				{
					goto end_IL_020b;
				}
				if (text != null && text.Contains("5 minutes"))
				{
					MessageWindow messageWindow2 = new MessageWindow("It is possible to change the IP for \n this user only once every 5 minutes.", MessageWindowType.Error);
					messageWindow2.Owner = this;
					messageWindow2.ShowDialog();
					goto end_IL_020b;
				}
				bool flag = false;
				if (!string.IsNullOrWhiteSpace(text))
				{
					string text2 = text.Trim().ToLowerInvariant();
					flag = text2.Contains("ok") || text2.Contains("valid") || text2.Contains("success") || text2.Contains("true") || text2.Contains("correct") || text2.Contains("верн");
				}
				if (!flag)
				{
					MessageWindow messageWindow3 = new MessageWindow("Code is incorrect.", MessageWindowType.Error);
					messageWindow3.Owner = this;
					messageWindow3.ShowDialog();
					goto end_IL_020b;
				}
				goto end_IL_01b4;
				end_IL_020b:;
			}
			return;
			end_IL_01b4:;
		}
		catch (SocketException ex)
		{
			MessageBox.Show("Socket error: " + ex.Message, "Finish", MessageBoxButton.OK, MessageBoxImage.Hand);
			return;
		}
		catch (Exception value2)
		{
			MessageBox.Show($"Unexpected error: {value2}", "Finish", MessageBoxButton.OK, MessageBoxImage.Hand);
			return;
		}
		if (IsVisible)
		{
			DialogResult = true;
			Close();
		}
	}

	private void CodeTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
	{
		e.Handled = !DigitsOnlyRegex.IsMatch(e.Text);
	}

	private void CodeTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
	{
		if (e.DataObject.GetDataPresent(typeof(string)))
		{
			string input = (string)e.DataObject.GetData(typeof(string));
			if (!DigitsOnlyRegex.IsMatch(input))
			{
				e.CancelCommand();
			}
		}
		else
		{
			e.CancelCommand();
		}
	}

	private async void Resend_Click(object sender, RoutedEventArgs e)
	{
		string serverWesternPips = Global.ServerWesternPips;
		int port = 9024;
		try
		{
			using TcpClient client = new TcpClient();
			client.ReceiveTimeout = 5000;
			client.SendTimeout = 5000;
			await client.ConnectAsync(serverWesternPips, port);
			using NetworkStream networkStream = client.GetStream();
			using StreamReader reader = new StreamReader(networkStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, -1, leaveOpen: true);
			using StreamWriter writer = new StreamWriter(networkStream, Encoding.UTF8, -1, leaveOpen: true)
			{
				AutoFlush = true
			};
			await ReadLineWithTimeoutAsync(reader, 2000);
			string oldIpAddress = Global.OldIpAddress;
			string newIpAddress = Global.NewIpAddress;
			string login = Global.Login;
			string value = $"{oldIpAddress}|{newIpAddress}|{login}";
			await writer.WriteLineAsync(value);
			await ReadLineWithTimeoutAsync(reader, 4000);
		}
		catch (SocketException ex)
		{
			MessageBox.Show("Socket error: " + ex.Message, "Resend code", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
		catch (Exception ex2)
		{
			MessageBox.Show("Connection closed or no data: " + ex2.Message, "Resend code", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		await StartResendCooldownAsync(5);
	}

	private async Task SendCodeEmailAsync()
	{
		_ = 3;
		try
		{
			string serverWesternPips = Global.ServerWesternPips;
			int port = 9024;
			using TcpClient client = new TcpClient();
			await client.ConnectAsync(serverWesternPips, port).ConfigureAwait(continueOnCapturedContext: false);
			using NetworkStream networkStream = client.GetStream();
			using StreamReader reader = new StreamReader(networkStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, -1, leaveOpen: true);
			using StreamWriter writer = new StreamWriter(networkStream, Encoding.UTF8, -1, leaveOpen: true)
			{
				AutoFlush = true
			};
			await ReadLineWithTimeoutAsync(reader, 1000).ConfigureAwait(continueOnCapturedContext: false);
			string oldIpAddress = Global.OldIpAddress;
			string newIpAddress = Global.NewIpAddress;
			string login = Global.Login;
			await writer.WriteLineAsync($"{oldIpAddress}|{newIpAddress}|{login}").ConfigureAwait(continueOnCapturedContext: false);
			await ReadLineWithTimeoutAsync(reader, 2000).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
	}

	private async Task StartResendCooldownAsync(int seconds)
	{
		try
		{
			if (!IsVisible || ResendLink == null)
			{
				return;
			}
			ResendLink.IsEnabled = false;
			for (int i = seconds; i > 0; i--)
			{
				ResendLink.Inlines.Clear();
				ResendLink.Inlines.Add($"Resend code ({i})");
				await Task.Delay(1000);
				if (!IsVisible)
				{
					return;
				}
			}
			ResendLink.Inlines.Clear();
			ResendLink.Inlines.Add("Resend code");
			ResendLink.IsEnabled = true;
		}
		catch
		{
		}
	}

	private static async Task<string> ReadLineWithTimeoutAsync(StreamReader reader, int timeoutMs)
	{
		_ = 1;
		try
		{
			Task<string?> readTask = reader.ReadLineAsync();
			if (await Task.WhenAny(readTask, Task.Delay(timeoutMs)).ConfigureAwait(continueOnCapturedContext: false) == readTask)
			{
				try
				{
					return await readTask.ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
					return null;
				}
			}
			return null;
		}
		catch
		{
			return null;
		}
	}}
