using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Sam.Helpers;

public static class RegistryExtensions
{
	public enum RegistryHiveType
	{
		X86,
		X64
	}

	[Flags]
	public enum RegistryAccessMask
	{
		QueryValue = 1,
		SetValue = 2,
		CreateSubKey = 4,
		EnumerateSubKeys = 8,
		Notify = 0x10,
		CreateLink = 0x20,
		WoW6432 = 0x200,
		Wow6464 = 0x100,
		Write = 0x20006,
		Read = 0x20019,
		Execute = Read,
		AllAccess = 0xF003F
	}

	private static readonly Dictionary<RegistryHive, nuint> _hiveKeys = new Dictionary<RegistryHive, nuint>
	{
		{
			RegistryHive.ClassesRoot,
			new UIntPtr(2147483648u)
		},
		{
			RegistryHive.CurrentConfig,
			new UIntPtr(2147483653u)
		},
		{
			RegistryHive.CurrentUser,
			new UIntPtr(2147483649u)
		},
		{
			RegistryHive.LocalMachine,
			new UIntPtr(2147483650u)
		},
		{
			RegistryHive.PerformanceData,
			new UIntPtr(2147483652u)
		},
		{
			RegistryHive.Users,
			new UIntPtr(2147483651u)
		}
	};

	private static readonly Dictionary<RegistryHiveType, RegistryAccessMask> _accessMasks = new Dictionary<RegistryHiveType, RegistryAccessMask>
	{
		{
			RegistryHiveType.X64,
			RegistryAccessMask.Wow6464
		},
		{
			RegistryHiveType.X86,
			RegistryAccessMask.WoW6432
		}
	};

	[DllImport("advapi32.dll", CharSet = CharSet.Auto)]
	public static extern int RegOpenKeyEx(nuint hKey, string subKey, uint ulOptions, uint samDesired, out nint hkResult);

	public static RegistryKey OpenBaseKey(RegistryHive registryHive, RegistryHiveType registryType)
	{
		nuint num = _hiveKeys[registryHive];
		if (Environment.OSVersion.Platform == PlatformID.Win32NT && Environment.OSVersion.Version.Major > 5)
		{
			RegistryKey registryKey = TryOpenManagedBaseKey(registryHive, registryType);
			if (registryKey != null)
			{
				return registryKey;
			}
			RegistryAccessMask samDesired = RegistryAccessMask.QueryValue | RegistryAccessMask.SetValue | RegistryAccessMask.CreateSubKey | RegistryAccessMask.EnumerateSubKeys | _accessMasks[registryType];
			int num2 = RegOpenKeyEx(num, string.Empty, 0u, (uint)samDesired, out var hkResult);
			switch (num2)
			{
			case 0:
			{
				Type type = typeof(SafeHandleZeroOrMinusOneIsInvalid).Assembly.GetType("Microsoft.Win32.SafeHandles.SafeRegistryHandle");
				object obj = (type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[2]
				{
					typeof(nint),
					typeof(bool)
				}, null) ?? type.GetConstructor(BindingFlags.Instance | BindingFlags.Public, null, new Type[2]
				{
					typeof(nint),
					typeof(bool)
				}, null)).Invoke(new object[2] { hkResult, true });
				ConstructorInfo constructor = typeof(RegistryKey).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[2]
				{
					type,
					typeof(bool)
				}, null);
				ConstructorInfo constructor2 = typeof(RegistryKey).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[5]
				{
					typeof(nint),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(bool)
				}, null);
				object obj2;
				if (constructor2 != null)
				{
					obj2 = constructor2.Invoke(new object[5]
					{
						hkResult,
						true,
						false,
						false,
						num == _hiveKeys[RegistryHive.PerformanceData]
					});
				}
				else
				{
					obj2 = ((!(constructor != null)) ? typeof(RegistryKey).GetMethod("FromHandle", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { type }, null).Invoke(null, new object[1] { obj }) : constructor.Invoke(new object[2] { obj, true }));
				}
				typeof(RegistryKey).GetField("keyName", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(obj2, string.Empty);
				return (RegistryKey)obj2;
			}
			case 2:
				return null;
			default:
				throw new Win32Exception(num2);
			}
		}
		throw new PlatformNotSupportedException("The platform or operating system must be Windows XP or later.");
	}

	private static RegistryKey TryOpenManagedBaseKey(RegistryHive registryHive, RegistryHiveType registryType)
	{
		try
		{
			RegistryView view = ((registryType == RegistryHiveType.X64) ? RegistryView.Registry64 : RegistryView.Registry32);
			RegistryKey registryKey = RegistryKey.OpenBaseKey(registryHive, view);
			string text = registryKey.Name;
			int num = text.IndexOf('\\');
			if (num >= 0)
			{
				text = text.Substring(num + 1);
			}
			if (text.Length > 0)
			{
				registryKey.OpenSubKey(text, writable: false)?.Close();
			}
			return registryKey;
		}
		catch
		{
			return null;
		}
	}
}
