using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Ookii.Dialogs.Wpf;
using Sam.Helpers;
using Sam.Services;

namespace Sam;

public partial class ExpertInstaller : Window, IComponentConnector
{
	private readonly ObservableCollection<ChooseTerminalItem> Items = new ObservableCollection<ChooseTerminalItem>();

	private readonly ManualResetEvent mre = new ManualResetEvent(initialState: false);

	private readonly MetatraderInstance.MetatraderVersion version;

	private bool closing;

	private const string vcX86Key = "SOFTWARE\\Microsoft\\VisualStudio\\14.0\\VC\\Runtimes\\x86";

	private const string vcX64Key = "SOFTWARE\\Microsoft\\VisualStudio\\14.0\\VC\\Runtimes\\x64";

	private const string vcX86Url = "https://westernpips.com/vc_redist.x86.exe";

	private const string vcX64Url = "https://westernpips.com/vc_redist.x64.exe";

	private bool vcBusy;

	public ExpertInstaller(MetatraderInstance.MetatraderVersion version)
	{
		InitializeComponent();
		this.version = version;
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		Title = ((version == MetatraderInstance.MetatraderVersion.Version4) ? Global.LanguageKey("locInstallMT4EA") : Global.LanguageKey("locInstallMT5EA"));
		addFolder.IsEnabled = false;
		install.IsEnabled = false;
		UpdateVcRedistButton();
		new Thread(BackThread).Start();
	}

	private void BackThread()
	{
		List<MetatraderInstance> instances = ((version == MetatraderInstance.MetatraderVersion.Version4) ? MetatraderInstance.GetMetatrader4Instances() : MetatraderInstance.GetMetatrader5Instances());
		mre.Set();
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
		{
			if (!closing)
			{
				foreach (MetatraderInstance item2 in instances)
				{
					ChooseTerminalItem item = new ChooseTerminalItem
					{
						IsChecked = true,
						MT = item2,
						Image = LoadTerminalImage(item2)
					};
					Items.Add(item);
				}
				list.ItemsSource = Items;
				circular.Visibility = Visibility.Collapsed;
				addFolder.IsEnabled = true;
				install.IsEnabled = true;
			}
		}), Array.Empty<object>());
	}

	private void AddFolder_Click(object sender, RoutedEventArgs e)
	{
		VistaFolderBrowserDialog vistaFolderBrowserDialog = new VistaFolderBrowserDialog();
		if (vistaFolderBrowserDialog.ShowDialog() != true)
		{
			return;
		}
		string selectedPath = vistaFolderBrowserDialog.SelectedPath;
		List<MetatraderInstance> list = new List<MetatraderInstance>();
		string? fileNameWithoutExtension = Path.GetFileNameWithoutExtension(selectedPath);
		MetatraderInstance.checkAndAddLocation(fileNameWithoutExtension, selectedPath, selectedPath, list, version);
		MetatraderInstance.checkAndAddLocation(fileNameWithoutExtension, selectedPath, MetatraderInstance.roaming_folder(selectedPath), list, version);
		if (list.Count > 0)
		{
			if (list.Count > 1)
			{
				list[0].Cross.Add(list[1]);
			}
			ChooseTerminalItem item = new ChooseTerminalItem
			{
				IsChecked = true,
				MT = list[0],
				Image = LoadTerminalImage(list[0])
			};
			Items.Add(item);
		}
	}

	private static BitmapImage LoadTerminalImage(MetatraderInstance mt)
	{
		try
		{
			if (!string.IsNullOrEmpty(mt.IconPath) && File.Exists(mt.IconPath))
			{
				return new BitmapImage(new Uri(mt.IconPath));
			}
		}
		catch
		{
		}
		try
		{
			return new BitmapImage(new Uri("pack://application:,,,/Resources/Images/AppIcon.ico"));
		}
		catch
		{
			return null;
		}
	}

	private void Install_Click(object sender, RoutedEventArgs e)
	{
		foreach (ChooseTerminalItem item in Items)
		{
			if (!item.IsChecked)
			{
				continue;
			}
			Install(item.MT);
			foreach (MetatraderInstance item2 in item.MT.Cross)
			{
				Install(item2);
			}
		}
		DialogResult = true;
	}

	private void WriteFile(string folder, string fileName, string embeddedName)
	{
		string path = Path.Combine(folder, fileName);
		byte[] bytes = Global.ReadEmbedded(embeddedName);
		try
		{
			Directory.CreateDirectory(folder);
			File.WriteAllBytes(path, bytes);
		}
		catch
		{
		}
	}

	private void Install(MetatraderInstance instance)
	{
		bool flag = version == MetatraderInstance.MetatraderVersion.Version4;
		string mQLFolder = instance.MQLFolder;
		Install(Path.Combine(mQLFolder, "Experts"), Path.Combine(mQLFolder, "Libraries"));
		mQLFolder = instance.ExeFolder;
		string path = Path.Combine(mQLFolder, flag ? "MQL4" : "MQL5");
		Install(Path.Combine(path, "Experts"), Path.Combine(path, "Libraries"));
	}

	private void Install(string expertsFolder, string librariesFolder)
	{
		if (version == MetatraderInstance.MetatraderVersion.Version4)
		{
			WriteFile(expertsFolder, "WesternpipsConnector4.ex4", "WesternpipsConnector4.ex4");
			WriteFile(librariesFolder, "MTConnector.dll", "MTConnector.dll");
		}
		else
		{
			WriteFile(expertsFolder, "WesternpipsConnector5.ex5", "WesternpipsConnector5.ex5");
			WriteFile(librariesFolder, "MT5Connector.dll", "MT5Connector.dll");
		}
	}

	private bool IsVcRedistInstalled()
	{
		bool flag = version == MetatraderInstance.MetatraderVersion.Version4;
		RegistryView view = (flag ? RegistryView.Registry32 : RegistryView.Registry64);
		string name = (flag ? "SOFTWARE\\Microsoft\\VisualStudio\\14.0\\VC\\Runtimes\\x86" : "SOFTWARE\\Microsoft\\VisualStudio\\14.0\\VC\\Runtimes\\x64");
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view).OpenSubKey(name);
			if (registryKey == null)
			{
				return false;
			}
			if (registryKey.GetValue("Installed") is int num && num == 1)
			{
				return true;
			}
			if (registryKey.GetValue("Major") is int num2)
			{
				return num2 >= 14;
			}
		}
		catch
		{
		}
		return false;
	}

	private void UpdateVcRedistButton()
	{
		bool flag = IsVcRedistInstalled();
		installVcRedist.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
		if (!flag)
		{
			bool flag2 = version == MetatraderInstance.MetatraderVersion.Version4;
			string text = (flag2 ? Global.LanguageKey("locInstallVcRedistX86") : Global.LanguageKey("locInstallVcRedistX64"));
			if (string.IsNullOrEmpty(text))
			{
				text = (flag2 ? "Install VC++ x86" : "Install VC++ x64");
			}
			installVcRedist.Content = text;
		}
	}

	private void InstallVcRedist_Click(object sender, RoutedEventArgs e)
	{
		if (!vcBusy)
		{
			vcBusy = true;
			string parameter = ((version == MetatraderInstance.MetatraderVersion.Version4) ? "https://westernpips.com/vc_redist.x86.exe" : "https://westernpips.com/vc_redist.x64.exe");
			installVcRedist.Visibility = Visibility.Collapsed;
			vcProgress.Visibility = Visibility.Visible;
			vcProgress.IsIndeterminate = false;
			vcProgress.Value = 0.0;
			installVcRedist.IsEnabled = false;
			addFolder.IsEnabled = false;
			install.IsEnabled = false;
			new Thread(DownloadVcRedistThread).Start(parameter);
		}
	}

	private void SetUi(Action action)
	{
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)action, Array.Empty<object>());
	}

	private void VcFail(string message)
	{
		SetUi(() =>
		{
			vcBusy = false;
			vcProgress.Value = 0.0;
			vcProgress.Visibility = Visibility.Collapsed;
			UpdateVcRedistButton();
			addFolder.IsEnabled = true;
			install.IsEnabled = true;
			MessageWindow.Show(message, MessageWindowType.Error);
		});
	}

	private void DownloadVcRedistThread(object data)
	{
		string requestUri = (string)data;
		string path = ((version == MetatraderInstance.MetatraderVersion.Version4) ? "vc_redist.x86.exe" : "vc_redist.x64.exe");
		string text = Path.Combine(Path.GetTempPath(), "Sam");
		string text2 = Path.Combine(text, path);
		try
		{
			Directory.CreateDirectory(text);
			using HttpClient httpClient = new HttpClient
			{
				Timeout = TimeSpan.FromMinutes(10L)
			};
			using HttpResponseMessage httpResponseMessage = httpClient.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
			httpResponseMessage.EnsureSuccessStatusCode();
			long? contentLength = httpResponseMessage.Content.Headers.ContentLength;
			using Stream stream = httpResponseMessage.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
			using FileStream fileStream = new FileStream(text2, FileMode.Create, FileAccess.Write, FileShare.None, 81920);
			byte[] array = new byte[81920];
			long num = 0L;
			int num2 = -1;
			int num3;
			while ((num3 = stream.Read(array, 0, array.Length)) > 0)
			{
				fileStream.Write(array, 0, num3);
				num += num3;
				if (contentLength > 0)
				{
					int num4 = (int)(num * 100 / contentLength.Value);
					if (num4 != num2)
					{
						num2 = num4;
						int p = num4;
						SetUi(() =>
						{
							vcProgress.Value = p;
						});
					}
				}
				else
				{
					SetUi(() =>
					{
						vcProgress.IsIndeterminate = true;
					});
				}
			}
		}
		catch (Exception ex)
		{
			try
			{
				File.Delete(text2);
			}
			catch
			{
			}
			VcFail("Failed to download vc_redist: " + ex.Message);
			return;
		}
		SetUi(() =>
		{
			vcProgress.Value = 100.0;
		});
		InstallVcRedistThread(text2);
	}

	private void InstallVcRedistThread(string tempPath)
	{
		ProcessStartInfo processStartInfo = new ProcessStartInfo
		{
			FileName = tempPath,
			Arguments = "/install /quiet /norestart",
			UseShellExecute = true,
			Verb = "runas"
		};
		try
		{
			Process process = Process.Start(processStartInfo);
			if (process == null)
			{
				VcFail("Failed to start vc_redist installer.");
				return;
			}
			while (!process.WaitForExit(100))
			{
				SetUi(() =>
				{
					vcProgress.IsIndeterminate = false;
					if (vcProgress.Value < 99.0)
					{
						vcProgress.Value++;
					}
				});
			}
			int exitCode = process.ExitCode;
			SetUi(() =>
			{
				vcBusy = false;
				vcProgress.Value = 100.0;
				vcProgress.Visibility = Visibility.Collapsed;
				UpdateVcRedistButton();
				addFolder.IsEnabled = true;
				install.IsEnabled = true;
				if (exitCode == 0 || exitCode == 3010)
				{
					MessageWindow.Show("Visual C++ Redistributable installed successfully.", MessageWindowType.Information);
				}
				else if (exitCode == 3010)
				{
					MessageWindow.Show("Visual C++ Redistributable installed, restart required.", MessageWindowType.Information);
				}
				else if (exitCode == 1638)
				{
					MessageWindow.Show("A newer version is already installed.", MessageWindowType.Information);
				}
				else
				{
					MessageWindow.Show($"vc_redist failed with exit code {exitCode}.", MessageWindowType.Error);
				}
			});
		}
		catch (Win32Exception) when (processStartInfo.Verb == "runas")
		{
			VcFail("Administrator rights required to install Visual C++ Redistributable.");
		}
		catch (Exception ex2)
		{
			VcFail("Failed to run installer: " + ex2.Message);
		}
	}

	private void Cancel_Click(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		closing = true;
		mre.WaitOne();
	}}
