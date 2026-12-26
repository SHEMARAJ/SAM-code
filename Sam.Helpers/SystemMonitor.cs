using System;
using System.Diagnostics;
using System.IO;

namespace Sam.Helpers;

public static class SystemMonitor
{
	private static DriveInfo[] _drives;

	private static PerformanceCounter _cpuCounter;

	private static PerformanceCounter _ramCounter;

	public static double CpuUsage { get; private set; }

	public static double MemoryUsage { get; private set; }

	public static double DiskUsage { get; private set; }

	static SystemMonitor()
	{
		_cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
		_ramCounter = new PerformanceCounter("Memory", "Available MBytes");
		_drives = DriveInfo.GetDrives();
	}

	public static void Update()
	{
		CpuUsage = _cpuCounter.NextValue();
		float num = _ramCounter.NextValue();
		double num2 = (double)GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1048576.0;
		MemoryUsage = ((num2 > 0.0) ? (100.0 * (num2 - (double)num) / num2) : 0.0);
		DiskUsage = GetDiskUsage();
	}

	private static double GetDiskUsage()
	{
		double num = 0.0;
		double num2 = 0.0;
		try
		{
			DriveInfo[] drives = _drives;
			foreach (DriveInfo driveInfo in drives)
			{
				if (driveInfo.IsReady && driveInfo.DriveType == DriveType.Fixed)
				{
					num += (double)driveInfo.TotalSize;
					num2 += (double)driveInfo.AvailableFreeSpace;
				}
			}
		}
		catch
		{
		}
		if (!(num > 0.0))
		{
			return 0.0;
		}
		return 100.0 * (num - num2) / num;
	}
}
