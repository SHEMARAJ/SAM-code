using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using Westernpips.Api.Client;
using Westernpips.Api.Client.Dto;
using Westernpips.Api.Client.Enums;
using Sam.Models;

namespace Sam.Services;

public static class Global
{
	public static string TelegramOfficialChannel;

	public static string TelegramFAQGroup;

	public static string VersionEA;

	public static string PathLogs;

	public static string PathLogsFix;

	public static string OldIpAddress;

	public static string NewIpAddress;

	public static string ServerWesternPips { get; set; }

	public static string ServerAddress { get; set; }

	public static string ConfigurationServerAddress { get; set; }

	public static string ConfigurationOidcAuthority { get; set; }

	public static string ConfigurationOidcClientId { get; set; }

	public static string ConfigurationOidcClientSecret { get; set; }

	public static string ConfigurationOidcScope { get; set; }

	public static string ServerStrategiesAddress { get; set; }

	public static string MT4LoginIdPath { get; set; }

	public static string MT5LoginIdPath { get; set; }

	public static Client ApiClient { get; set; }

	public static string Login { get; set; }

	public static string HostId { get; set; }

	public static SubscriptionLoginResponseDto Subscription { get; set; }

	public static Version ClientVersion { get; set; }

	public static string ClientVersionDisplay { get; set; }

	public static Version UpdateVersion { get; set; }

	public static string UpdateVersionDisplay { get; set; }

	public static string LastTicksFolder { get; set; }

	public static string LastPresetsFolder { get; set; }

	static Global()
	{
		ServerWesternPips = "185.95.16.142";
		ServerAddress = "http://185.95.16.142:8082";
		ConfigurationServerAddress = "http://185.223.252.61:8025";
		ConfigurationOidcAuthority = "https://id.westernpips.com/connect/token";
		ConfigurationOidcClientId = "private7.app";
		ConfigurationOidcClientSecret = "3Mc^37Nm2SXNAYgdKY)rv4b9az}Rj$srjTP92cpm)bP{weN(]s7Toj7oLCjKwM";
		ConfigurationOidcScope = "";
		ServerStrategiesAddress = "http://185.95.16.142:5503";
		MT4LoginIdPath = "http://176.124.210.18:8091";
		MT5LoginIdPath = "http://176.124.210.18:8090";
		TelegramOfficialChannel = "https://t.me/westernpips_hft_trading";
		TelegramFAQGroup = "https://t.me/hft_trading";
		VersionEA = "7.6";
		PathLogs = Path.Combine(AppContext.BaseDirectory, ".logs");
		PathLogsFix = Path.Combine(PathLogs, "fix");
		LastTicksFolder = string.Empty;
		LastPresetsFolder = string.Empty;
		OldIpAddress = string.Empty;
		NewIpAddress = string.Empty;
		ClientVersion = typeof(Global).Assembly.GetName().Version;
		if (ClientVersion.Revision > 0)
		{
			ClientVersionDisplay = $"{ClientVersion.Build}.{ClientVersion.Revision}";
		}
		else
		{
			ClientVersionDisplay = ClientVersion.Build.ToString();
		}
	}

	private static string CoerseInitialDirectory(string directory)
	{
		while (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
		{
			try
			{
				directory = Path.GetDirectoryName(directory);
			}
			catch
			{
				directory = null;
			}
		}
		if (string.IsNullOrEmpty(directory))
		{
			directory = Environment.GetFolderPath(Environment.SpecialFolder.MyComputer);
		}
		return directory;
	}

	public static string OpenFileDialog(string filter, string initialDirectory)
	{
		initialDirectory = CoerseInitialDirectory(initialDirectory);
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			InitialDirectory = initialDirectory,
			Filter = filter
		};
		try
		{
			if (openFileDialog.ShowDialog() == true)
			{
				return openFileDialog.FileName;
			}
		}
		catch
		{
			openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyComputer);
			if (openFileDialog.ShowDialog() == true)
			{
				return openFileDialog.FileName;
			}
		}
		return null;
	}

	public static string SaveFileDialog(string filter, string initialDirectory)
	{
		initialDirectory = CoerseInitialDirectory(initialDirectory);
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			InitialDirectory = initialDirectory,
			Filter = filter
		};
		try
		{
			if (saveFileDialog.ShowDialog() == true)
			{
				return saveFileDialog.FileName;
			}
		}
		catch
		{
			saveFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyComputer);
			if (saveFileDialog.ShowDialog() == true)
			{
				return saveFileDialog.FileName;
			}
		}
		return null;
	}

	public static byte[] ReadEmbedded(string name)
	{
		using Stream stream = typeof(App).Assembly.GetManifestResourceStream("Sam.Resources.Embedded." + name);
		if (stream != null)
		{
			byte[] array = new byte[16384];
			using MemoryStream memoryStream = new MemoryStream();
			int count;
			while ((count = stream.Read(array, 0, array.Length)) > 0)
			{
				memoryStream.Write(array, 0, count);
			}
			return memoryStream.ToArray();
		}
		return Array.Empty<byte>();
	}

	public static void SetLanguage(Language language)
	{
		Collection<ResourceDictionary> mergedDictionaries = Application.Current.Resources.MergedDictionaries;
		ResourceDictionary resourceDictionary = mergedDictionaries.FirstOrDefault((ResourceDictionary x) => x.Source?.ToString().Contains("Languages/") ?? false);
		string text = "pack://application:,,,/Sam;component/Languages/";
		text += ((language == Language.English) ? "English.xaml" : "Chinese.xaml");
		ResourceDictionary item = new ResourceDictionary
		{
			Source = new Uri(text)
		};
		if (resourceDictionary != null)
		{
			int num = mergedDictionaries.IndexOf(resourceDictionary);
			mergedDictionaries.Insert(num + 1, item);
			mergedDictionaries.Remove(resourceDictionary);
		}
		else
		{
			mergedDictionaries.Add(item);
		}
	}

	public static string LanguageKey(string key)
	{
		ResourceDictionary resourceDictionary = Application.Current.Resources.MergedDictionaries.FirstOrDefault((ResourceDictionary x) => x.Source.ToString().Contains("Languages/"));
		if (resourceDictionary != null && resourceDictionary.Contains(key) && resourceDictionary[key] is string result)
		{
			return result;
		}
		return "";
	}

	public static void TrySendConfigFile(ConfigFileType fileType, string pathname)
	{
		try
		{
			if (ApiClient == null)
			{
				return;
			}
			using FileStream stream = new FileStream(pathname, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			using StreamReader streamReader = new StreamReader(stream);
			string content = streamReader.ReadToEnd();
			Task.Run(async () =>
			{
				try
				{
					await ApiClient.CreateConfigFileAsync(fileType, content).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
	}
}
