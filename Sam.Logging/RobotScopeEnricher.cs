using System.Collections.Generic;
using Serilog.Core;
using Serilog.Events;

namespace Sam.Logging;

public sealed class RobotScopeEnricher : ILogEventEnricher
{
	public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
	{
		List<string> list = new List<string>(2);
		Append(logEvent, "Robot", list);
		Append(logEvent, "Login", list);
		if (list.Count != 0)
		{
			logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("Scope", "[" + string.Join(", ", list) + "]"));
		}
	}

	private static void Append(LogEvent logEvent, string name, List<string> parts)
	{
		if (logEvent.Properties.TryGetValue(name, out LogEventPropertyValue value) && value is ScalarValue { Value: not null } scalarValue)
		{
			string text = scalarValue.Value.ToString();
			if (!string.IsNullOrWhiteSpace(text))
			{
				parts.Add(text);
			}
		}
	}
}
