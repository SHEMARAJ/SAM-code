using System;

namespace Sam.Connectors;

[AttributeUsage(AttributeTargets.Class)]
public class ConnectionEditorAttribute(Type type) : Attribute
{
	public Type Type { get; } = type;
}
