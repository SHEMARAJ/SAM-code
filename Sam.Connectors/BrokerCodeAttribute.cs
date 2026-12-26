using System;

namespace Sam.Connectors;

[AttributeUsage(AttributeTargets.Class)]
public class BrokerCodeAttribute(string code) : Attribute
{
	public string Code { get; } = code;
}
