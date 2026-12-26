using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Serilog;
using Serilog.Configuration;
using Serilog.Events;
using TradingAPI.MT4Server;
using Sam.Connectors;
using Sam.Logging;
using Sam.Services;
using mtapi.mt5;

namespace Sam;

public partial class App : Application
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static Func<string, bool> _003C_003E9__2_0;

		public static DispatcherUnhandledExceptionEventHandler _003C_003E9__6_0;

		public static UnhandledExceptionEventHandler _003C_003E9__6_1;

		public static Func<Exception, bool> _003C_003E9__6_3;

		public static Func<Exception, bool> _003C_003E9__6_4;

		public static EventHandler<UnobservedTaskExceptionEventArgs> _003C_003E9__6_2;

		public static Func<string, string> _003C_003E9__13_0;

		internal bool _003COnStartup_003Eb__2_0(string a)
		{
			return a.StartsWith("--parent-pid=");
		}

		internal void _003CSetupGlobalExceptionHandling_003Eb__6_0(object sender, DispatcherUnhandledExceptionEventArgs args)
		{
			if (!IsApplicationShuttingDown())
			{
				LogCrash("UI Thread", args.Exception);
			}
			args.Handled = true;
		}

		internal void _003CSetupGlobalExceptionHandling_003Eb__6_1(object sender, UnhandledExceptionEventArgs args)
		{
			Exception ex = args.ExceptionObject as Exception;
			if (!IsApplicationShuttingDown() && ex != null)
			{
				LogCrash("Background Thread", ex);
			}
		}

		internal void _003CSetupGlobalExceptionHandling_003Eb__6_2(object? sender, UnobservedTaskExceptionEventArgs args)
		{
			ReadOnlyCollection<Exception> innerExceptions = args.Exception.Flatten().InnerExceptions;
			if (innerExceptions.All((Exception x) => x is mtapi.mt5.ConnectException || x is TradingAPI.MT4Server.ConnectException) && innerExceptions.Any((Exception x) => x.Message.Contains("Disconnected")))
			{
				args.SetObserved();
				return;
			}
			if (!IsApplicationShuttingDown())
			{
				LogCrash("Unobserved Task", args.Exception);
			}
			args.SetObserved();
		}

		internal bool _003CSetupGlobalExceptionHandling_003Eb__6_3(Exception x)
		{
			if (!(x is mtapi.mt5.ConnectException))
			{
				return x is TradingAPI.MT4Server.ConnectException;
			}
			return true;
		}

		internal bool _003CSetupGlobalExceptionHandling_003Eb__6_4(Exception x)
		{
			return x.Message.Contains("Disconnected");
		}

		internal string _003CRestartAsAdmin_003Eb__13_0(string a)
		{
			if (!a.Contains(' '))
			{
				return a;
			}
			return "\"" + a + "\"";
		}
	}

	private static readonly object _logLock = new object();

	public static MainWindow mainWindow;

	protected override async void OnStartup(StartupEventArgs e)
	{
		CreateLogger();
		if (CheckSingleInstance() && EnsureAdminRights())
		{
			SetupGlobalExceptionHandling();
			Login.PrepareCaсhedResult();
			CcxtExchangeList.PrepareExchanges();
			base.OnStartup(e);
			Login login = (Login)(MainWindow = new Login());
			login.Show();
			string text = e.Args.FirstOrDefault((string a) => a.StartsWith("--parent-pid="));
			if (text != null && int.TryParse(text.Split('=')[1], out var result))
			{
				await WaitForParentAndActivateAsync(result, login).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static bool IsApplicationShuttingDown()
	{
		Application current = Application.Current;
		if (current == null)
		{
			return true;
		}
		if (((DispatcherObject)current).Dispatcher.HasShutdownStarted)
		{
			return true;
		}
		return false;
	}

	private static void LogCrash(string source, Exception ex)
	{
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(19, 2, stringBuilder2);
		handler.AppendLiteral("=== ");
		handler.AppendFormatted(DateTime.Now, "yyyy-MM-dd HH:mm:ss.fff");
		handler.AppendLiteral(" | Source: ");
		handler.AppendFormatted(source);
		handler.AppendLiteral(" ===");
		stringBuilder3.AppendLine(ref handler);
		int num = 0;
		while (ex != null)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(9, 2, stringBuilder2);
			handler.AppendLiteral("[");
			handler.AppendFormatted(num);
			handler.AppendLiteral("] Type: ");
			handler.AppendFormatted(ex.GetType().FullName);
			stringBuilder4.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 2, stringBuilder2);
			handler.AppendLiteral("[");
			handler.AppendFormatted(num);
			handler.AppendLiteral("] Message: ");
			handler.AppendFormatted(ex.Message);
			stringBuilder5.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder6 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 2, stringBuilder2);
			handler.AppendLiteral("[");
			handler.AppendFormatted(num);
			handler.AppendLiteral("] Source: ");
			handler.AppendFormatted(ex.Source);
			stringBuilder6.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder7 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder2);
			handler.AppendLiteral("[");
			handler.AppendFormatted(num);
			handler.AppendLiteral("] TargetSite: ");
			handler.AppendFormatted(ex.TargetSite);
			stringBuilder7.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder8 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder2);
			handler.AppendLiteral("[");
			handler.AppendFormatted(num);
			handler.AppendLiteral("] StackTrace:");
			stringBuilder8.AppendLine(ref handler);
			stringBuilder.AppendLine(ex.StackTrace);
			stringBuilder.AppendLine(new string('-', 80));
			ex = ex.InnerException;
			num++;
		}
		Log.Error(stringBuilder.ToString());
	}

	private void CreateLogger()
	{
		string logPath = Path.Combine(Global.PathLogs, "log-.txt");
		Log.Logger = new LoggerConfiguration().MinimumLevel.Information().MinimumLevel.Override("Microsoft", LogEventLevel.Warning).Enrich.FromLogContext().Enrich.With(new RobotScopeEnricher()).WriteTo.Async((LoggerSinkConfiguration sink) =>
		{
			string path = logPath;
			long? fileSizeLimitBytes = 314572800L;
			TimeSpan? retainedFileTimeLimit = TimeSpan.FromDays(3);
			sink.File(path, LogEventLevel.Verbose, "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Scope} {Message:lj}{NewLine}{Exception}", null, fileSizeLimitBytes, null, buffered: false, shared: false, null, RollingInterval.Day, rollOnFileSizeLimit: true, null, null, null, retainedFileTimeLimit);
		}).CreateLogger();
	}

	private void SetupGlobalExceptionHandling()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected Obj, but got Unknown
		DispatcherUnhandledExceptionEventHandler val = _003C_003Ec._003C_003E9__6_0;
		if (val == null)
		{
			DispatcherUnhandledExceptionEventHandler val2 = (object sender, DispatcherUnhandledExceptionEventArgs args) =>
			{
				if (!IsApplicationShuttingDown())
				{
					LogCrash("UI Thread", args.Exception);
				}
				args.Handled = true;
			};
			_003C_003Ec._003C_003E9__6_0 = val2;
			val = val2;
		}
		DispatcherUnhandledException += val;
		AppDomain.CurrentDomain.UnhandledException += (object sender, UnhandledExceptionEventArgs args) =>
		{
			Exception ex = args.ExceptionObject as Exception;
			if (!IsApplicationShuttingDown() && ex != null)
			{
				LogCrash("Background Thread", ex);
			}
		};
		TaskScheduler.UnobservedTaskException += (object? sender, UnobservedTaskExceptionEventArgs args) =>
		{
			ReadOnlyCollection<Exception> innerExceptions = args.Exception.Flatten().InnerExceptions;
			if (innerExceptions.All((Exception x) => x is mtapi.mt5.ConnectException || x is TradingAPI.MT4Server.ConnectException) && innerExceptions.Any((Exception x) => x.Message.Contains("Disconnected")))
			{
				args.SetObserved();
			}
			else
			{
				if (!IsApplicationShuttingDown())
				{
					LogCrash("Unobserved Task", args.Exception);
				}
				args.SetObserved();
			}
		};
	}

	private void ShowErrorMessageBox(string message, string title)
	{
		try
		{
			((DispatcherObject)Application.Current).Dispatcher.Invoke((Action)(() =>
			{
				MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Hand, MessageBoxResult.None, MessageBoxOptions.DefaultDesktopOnly);
			}));
		}
		catch
		{
		}
	}

	private async Task WaitForParentAndActivateAsync(int parentPid, Window window)
	{
		try
		{
			using Process parentProcess = Process.GetProcessById(parentPid);
			await parentProcess.WaitForExitAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (ArgumentException)
		{
		}
		((DispatcherObject)window).Dispatcher.Invoke((Action)(() =>
		{
			try
			{
				window.Activate();
				window.Focus();
			}
			catch
			{
			}
		}));
	}

	private bool CheckSingleInstance()
	{
		using Process process = Process.GetCurrentProcess();
		string processName = process.ProcessName;
		string text = process.MainModule?.FileName;
		if (text == null)
		{
			return true;
		}
		Process[] array = null;
		try
		{
			array = Process.GetProcessesByName(processName);
			int num = 0;
			Process[] array2 = array;
			foreach (Process process2 in array2)
			{
				try
				{
					string text2 = process2.MainModule?.FileName;
					if (text2 != null && text2.Equals(text, StringComparison.OrdinalIgnoreCase))
					{
						num++;
					}
				}
				catch (Win32Exception)
				{
				}
				finally
				{
					process2.Dispose();
				}
				if (num > 1)
				{
					break;
				}
			}
			if (num > 1)
			{
				MessageWindow.Show("Another copy of " + processName + " is running from the same folder.", MessageWindowType.Error);
				Application.Current.Shutdown();
				return false;
			}
		}
		finally
		{
			if (array != null)
			{
				Process[] array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					array2[i].Dispose();
				}
			}
		}
		return true;
	}

	private bool EnsureAdminRights()
	{
		if (!IsInProtectedFolder() || IsRunningAsAdmin())
		{
			return true;
		}
		RestartAsAdmin();
		return false;
	}

	private static bool IsInProtectedFolder()
	{
		string directoryName = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule?.FileName);
		if (string.IsNullOrEmpty(directoryName))
		{
			return false;
		}
		directoryName = directoryName.TrimEnd(new char[2] { '\\', '/' });
		string[] array = new string[5]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
			Environment.GetFolderPath(Environment.SpecialFolder.Windows),
			Environment.GetFolderPath(Environment.SpecialFolder.System),
			Environment.GetFolderPath(Environment.SpecialFolder.SystemX86)
		};
		foreach (string text in array)
		{
			if (!string.IsNullOrEmpty(text))
			{
				string value = text.TrimEnd(new char[2] { '\\', '/' });
				if (directoryName.StartsWith(value, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool IsRunningAsAdmin()
	{
		using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
		return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
	}

	private void RestartAsAdmin()
	{
		string text = Process.GetCurrentProcess().MainModule?.FileName;
		if (text == null)
		{
			MessageWindow.Show("Unable to determine path to executable file.", MessageWindowType.Error);
			Application.Current.Shutdown();
			return;
		}
		try
		{
			int id = Process.GetCurrentProcess().Id;
			IEnumerable<string> values = from a in Environment.GetCommandLineArgs().Skip(1).Concat(new string[1] { $"--parent-pid={id}" })
				select (!a.Contains(' ')) ? a : ("\"" + a + "\"");
			Process.Start(new ProcessStartInfo
			{
				FileName = text,
				Verb = "runas",
				UseShellExecute = true,
				Arguments = string.Join(" ", values)
			});
		}
		catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
		{
			MessageWindow.Show("To work from this directory, administrator rights are required. The program will be closed.", MessageWindowType.Error);
		}
		catch (Exception ex2)
		{
			MessageWindow.Show("Failed to restart the program: " + ex2.Message, MessageWindowType.Error);
		}
		Application.Current.Shutdown();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		Log.CloseAndFlush();
		base.OnExit(e);
	}
}
