using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace Sam.Helpers;

public class MetatraderInstance
{
	public enum MetatraderVersion
	{
		Version4,
		Version5
	}

	public string ExeFolder { get; set; }

	public string DataFolder { get; set; }

	public string TerminalPath { get; set; }

	public string IconPath { get; set; }

	public string Name { get; set; }

	public string MQLFolder { get; set; }

	public string ProfilesFolder { get; set; }

	public string TemplatesFolder { get; set; }

	public MetatraderVersion Version { get; set; }

	public List<MetatraderInstance> Cross { get; set; }

	public override string ToString()
	{
		return Name + " " + Version;
	}

	public static List<MetatraderInstance> GetMetatrader4Instances()
	{
		return GetMetatraderInstances(MetatraderVersion.Version4);
	}

	public static List<MetatraderInstance> GetMetatrader5Instances()
	{
		return GetMetatraderInstances(MetatraderVersion.Version5);
	}

	public static List<MetatraderInstance> GetMetatraderInstances(MetatraderVersion version)
	{
		List<MetatraderInstance> list = new List<MetatraderInstance>();
		GetMetatraderInstancesFromRegistry(RegistryExtensions.RegistryHiveType.X86, version, list);
		GetMetatraderInstancesFromRegistry(RegistryExtensions.RegistryHiveType.X64, version, list);
		GetMetatraderInstancesFromSpecialFolder(Environment.SpecialFolder.ApplicationData, version, list);
		bool flag = false;
		while (!flag)
		{
			flag = true;
			for (int i = 0; i < list.Count; i++)
			{
				for (int j = i + 1; j < list.Count; j++)
				{
					if (list[i].ExeFolder == list[j].ExeFolder)
					{
						flag = false;
						list[i].Cross.Add(list[j]);
						list.RemoveAt(j);
						break;
					}
				}
				if (!flag)
				{
					break;
				}
			}
		}
		return list;
	}

	public static string get_roaming_terminal_folder(Environment.SpecialFolder specialFolder)
	{
		return Path.Combine(Path.Combine(Environment.GetFolderPath(specialFolder), "MetaQuotes"), "Terminal");
	}

	public static void GetMetatraderInstancesFromSpecialFolder(Environment.SpecialFolder specialFolder, MetatraderVersion version, List<MetatraderInstance> instances)
	{
		string path = get_roaming_terminal_folder(specialFolder);
		try
		{
			foreach (string item in Directory.GetDirectories(path).ToList())
			{
				try
				{
					string path2 = Path.Combine(item, "origin.txt");
					if (File.Exists(path2))
					{
						string text = File.ReadAllText(path2, Encoding.Unicode);
						checkAndAddLocation(Path.GetFileNameWithoutExtension(text), text, item, instances, version);
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	public static void GetMetatraderInstancesFromRegistry(RegistryExtensions.RegistryHiveType hive, MetatraderVersion version, List<MetatraderInstance> instances)
	{
		RegistryKey registryKey = null;
		RegistryKey registryKey2 = null;
		try
		{
			registryKey = RegistryExtensions.OpenBaseKey(RegistryHive.LocalMachine, hive);
			registryKey2 = registryKey.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall", writable: false);
			string[] subKeyNames = registryKey2.GetSubKeyNames();
			foreach (string subkey in subKeyNames)
			{
				AddInstance(registryKey2, subkey, instances, version);
			}
		}
		catch
		{
		}
		registryKey2?.Close();
		registryKey?.Close();
	}

	private static string to_hex_string(byte[] ba)
	{
		StringBuilder stringBuilder = new StringBuilder(ba.Length * 2);
		foreach (byte b in ba)
		{
			stringBuilder.AppendFormat("{0:X2}", b);
		}
		return stringBuilder.ToString();
	}

	public static string roaming_folder(string installLocation)
	{
		string s = installLocation.ToUpper();
		byte[] bytes = Encoding.Unicode.GetBytes(s);
		string path = to_hex_string(MD5.Create().ComputeHash(bytes));
		return Path.Combine(get_roaming_terminal_folder(Environment.SpecialFolder.ApplicationData), path);
	}

	public static void AddInstance(RegistryKey uninstallKey, string subkey, List<MetatraderInstance> instances, MetatraderVersion version)
	{
		RegistryKey registryKey = null;
		try
		{
			registryKey = uninstallKey.OpenSubKey(subkey);
			string text = registryKey.GetValue("DisplayName") as string;
			string obj = registryKey.GetValue("Publisher") as string;
			string text2 = registryKey.GetValue("InstallLocation") as string;
			if (obj.Contains("MetaQuotes") && !string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(text2))
			{
				checkAndAddLocation(text, text2, text2, instances, version);
				checkAndAddLocation(text, text2, roaming_folder(text2), instances, version);
			}
		}
		catch
		{
		}
		registryKey?.Close();
	}

	public static bool checkAndAddLocation(string displayName, string exeLocation, string dataLocation, List<MetatraderInstance> instances, MetatraderVersion version)
	{
		string text = Path.Combine(dataLocation, (version == MetatraderVersion.Version4) ? "MQL4" : "MQL5");
		if (Directory.Exists(text))
		{
			string text2 = Path.Combine(exeLocation, (version == MetatraderVersion.Version4) ? "terminal.exe" : "terminal64.exe");
			if (File.Exists(text2))
			{
				string text3 = Path.Combine(exeLocation, "terminal.ico");
				if (!File.Exists(text3))
				{
					text3 = null;
				}
				MetatraderInstance item = new MetatraderInstance
				{
					ExeFolder = exeLocation,
					DataFolder = dataLocation,
					Name = displayName,
					Version = version,
					TerminalPath = text2,
					IconPath = text3,
					MQLFolder = text,
					TemplatesFolder = Path.Combine(dataLocation, "templates"),
					ProfilesFolder = Path.Combine(dataLocation, "profiles"),
					Cross = new List<MetatraderInstance>()
				};
				instances.Add(item);
				return true;
			}
		}
		return false;
	}

	public static string GetEAVersion(byte[] data)
	{
		string text = "";
		try
		{
			for (int i = 680; data[i] != 0 && i < 688; i += 2)
			{
				text += Encoding.ASCII.GetString(data, i, 1);
			}
		}
		catch
		{
		}
		return text;
	}
}
