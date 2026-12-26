using System;
using Serilog;
using Serilog.Context;
using Serilog.Events;
using Sam.Services;

namespace Sam.Logging;

public static class RobotLog
{
	private sealed class CompositeScope(params IDisposable[] items) : IDisposable
	{
		public void Dispose()
		{
			for (int num = items.Length - 1; num >= 0; num--)
			{
				items[num]?.Dispose();
			}
		}
	}

	public const string RobotProperty = "Robot";

	public const string LoginProperty = "Login";

	public const string ScopeProperty = "Scope";

	public static IDisposable BeginScope(string robotName)
	{
		return new CompositeScope(LogContext.PushProperty("Robot", robotName ?? string.Empty), LogContext.PushProperty("Login", Global.Login ?? string.Empty));
	}

	public static void Write(string robotName, LogEventLevel level, string message)
	{
		using (BeginScope(robotName))
		{
			Log.Write(level, "{Message}", message ?? string.Empty);
		}
	}

	public static void Information(string robotName, string message)
	{
		Write(robotName, LogEventLevel.Information, message);
	}

	public static void Warning(string robotName, string message)
	{
		Write(robotName, LogEventLevel.Warning, message);
	}

	public static void Error(string robotName, string message)
	{
		Write(robotName, LogEventLevel.Error, message);
	}
}
