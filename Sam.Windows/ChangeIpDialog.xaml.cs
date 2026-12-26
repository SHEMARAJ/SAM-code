using System;
using System.CodeDom.Compiler;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using Sam.Services;

namespace Sam.Windows;

public partial class ChangeIpDialog : Window, IComponentConnector
{
	private ObservableCollection<TableColumn> QuotesChart1;

	private string ip_del = "";

	private string currentIp = "";

	private ChangeIpDialog()
	{
		InitializeComponent();
		QuotesChart1 = new ObservableCollection<TableColumn>();
	}

	public static async Task<ChangeIpDialog> CreateAsync()
	{
		ChangeIpDialog dialog = new ChangeIpDialog();
		await dialog.LoadDataAsync();
		return dialog;
	}

	private async Task LoadDataAsync()
	{
		Task<string> currentIpTask = GetCurrentIpAsync();
		Task<string[]> allowedIpsTask = GetAllowedIpsAsync();
		InlineArray2<Task> buffer = default;
		buffer[0] = currentIpTask;
		buffer[1] = allowedIpsTask;
		await Task.WhenAll(buffer);
		currentIp = currentIpTask.Result;
		string[] allowedIps = allowedIpsTask.Result;
		((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
		{
			textBox.Text = currentIp;
			QuotesChart1.Clear();
			string[] array = allowedIps;
			foreach (string ip in array)
			{
				QuotesChart1.Add(new TableColumn
				{
					Account = Global.Login,
					Ip = ip
				});
			}
			dataGridUpdate.ItemsSource = QuotesChart1;
		}));
	}

	private async Task<string> GetCurrentIpAsync()
	{
		_ = 1;
		try
		{
			string serverWesternPips = Global.ServerWesternPips;
			int port = 5000;
			using TcpClient client = new TcpClient();
			await client.ConnectAsync(serverWesternPips, port).ConfigureAwait(continueOnCapturedContext: false);
			using NetworkStream stream = client.GetStream();
			byte[] buffer = new byte[1024];
			StringBuilder result = new StringBuilder();
			while (true)
			{
				int num = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(continueOnCapturedContext: false);
				if (num == 0)
				{
					break;
				}
				result.Append(Encoding.UTF8.GetString(buffer, 0, num));
			}
			return result.ToString();
		}
		catch (Exception ex)
		{
			Console.WriteLine("Ошибка получения IP: " + ex.Message);
			return "";
		}
	}

	private async Task<string[]> GetAllowedIpsAsync()
	{
		_ = 2;
		try
		{
			string serverWesternPips = Global.ServerWesternPips;
			int port = 9001;
			string text = "c0ffee12-3456-789a-bcde-f0123456789a";
			string message = Global.Login + ":" + text;
			using TcpClient client = new TcpClient();
			await client.ConnectAsync(serverWesternPips, port).ConfigureAwait(continueOnCapturedContext: false);
			using NetworkStream stream = client.GetStream();
			byte[] bytes = Encoding.UTF8.GetBytes(message);
			await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(continueOnCapturedContext: false);
			byte[] buffer = new byte[1024];
			int count = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(continueOnCapturedContext: false);
			return Encoding.UTF8.GetString(buffer, 0, count).Split(',', StringSplitOptions.RemoveEmptyEntries);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Ошибка получения списка IP: " + ex.Message);
			return Array.Empty<string>();
		}
	}

	public void SetTable()
	{
		Task.Run(async () =>
		{
			string[] allowedIps = await GetAllowedIpsAsync().ConfigureAwait(continueOnCapturedContext: false);
			((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
			{
				QuotesChart1.Clear();
				string[] array = allowedIps;
				foreach (string ip in array)
				{
					QuotesChart1.Add(new TableColumn
					{
						Account = Global.Login,
						Ip = ip
					});
				}
				dataGridUpdate.Items.Refresh();
			}));
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private void dataGridView1_MouseUp_1(object sender, MouseButtonEventArgs e)
	{
		if (dataGridUpdate.SelectedItem is TableColumn { Account: not null, Ip: var ip })
		{
			ip_del = ip;
		}
	}

	private bool IsValidIPv4(string input)
	{
		if (IPAddress.TryParse(input, out IPAddress address))
		{
			return address.AddressFamily == AddressFamily.InterNetwork;
		}
		return false;
	}

	private void Update_Click_1(object sender, RoutedEventArgs e)
	{
		Global.NewIpAddress = textBox.Text;
		Global.OldIpAddress = ip_del;
		try
		{
			ChangeIpVerifyDialog changeIpVerifyDialog = new ChangeIpVerifyDialog
			{
				Owner = this
			};
			if (changeIpVerifyDialog.ShowDialog() != true)
			{
				return;
			}
			string enteredCode = changeIpVerifyDialog.EnteredCode;
			if (string.IsNullOrWhiteSpace(enteredCode) || enteredCode.Length < 4)
			{
				MessageWindow messageWindow = new MessageWindow("Invalid or empty code.", MessageWindowType.Error);
				messageWindow.Owner = this;
				messageWindow.ShowDialog();
				return;
			}
		}
		catch
		{
		}
		if (!IsValidIPv4(textBox.Text))
		{
			MessageWindow messageWindow2 = new MessageWindow("The IP address you entered is not valid. Please check and try again.", MessageWindowType.Error);
			messageWindow2.Owner = this;
			messageWindow2.ShowDialog();
			return;
		}
		try
		{
			if (ip_del == "")
			{
				MessageWindow messageWindow3 = new MessageWindow("Select the IP for UPDATE", MessageWindowType.Error);
				messageWindow3.Owner = this;
				messageWindow3.ShowDialog();
			}
			else
			{
				SetTable();
			}
		}
		catch
		{
		}
	}

	private void Update_Копировать_Click(object sender, RoutedEventArgs e)
	{
		if (!IsValidIPv4(textBox.Text))
		{
			MessageWindow messageWindow = new MessageWindow("The IP address you entered is not valid. Please check and try again.", MessageWindowType.Error);
			messageWindow.Owner = this;
			messageWindow.ShowDialog();
			return;
		}
		string serverIp = Global.ServerWesternPips;
		int serverPort = 9009;
		string login = Global.Login;
		string ipToAdd = textBox.Text;
		string key = "A7x9Bv2LmQw8ErT5YpZs1DfGhJk3UiOpL0MzN";
		Task.Run(async () =>
		{
			_ = 2;
			try
			{
				using TcpClient client = new TcpClient();
				await client.ConnectAsync(serverIp, serverPort).ConfigureAwait(continueOnCapturedContext: false);
				using NetworkStream stream = client.GetStream();
				string s = $"ADD_IP {login} {ipToAdd} {key}\n";
				byte[] bytes = Encoding.UTF8.GetBytes(s);
				await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(continueOnCapturedContext: false);
				byte[] buffer = new byte[1024];
				int count = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(continueOnCapturedContext: false);
				string response = Encoding.UTF8.GetString(buffer, 0, count);
				((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
				{
					MessageWindow messageWindow2 = new MessageWindow(response, MessageWindowType.Error);
					messageWindow2.Owner = this;
					messageWindow2.ShowDialog();
				}));
				SetTable();
			}
			catch (Exception ex)
			{
				Console.WriteLine("Ошибка: " + ex.Message);
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (e.ButtonState == MouseButtonState.Pressed)
		{
			DragMove();
		}
	}}
