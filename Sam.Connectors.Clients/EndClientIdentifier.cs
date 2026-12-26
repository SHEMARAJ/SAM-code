using QuickFix.Fields;

namespace Sam.Connectors.Clients;

public sealed class EndClientIdentifier : StringField
{
	public EndClientIdentifier()
		: base(526)
	{
	}

	public EndClientIdentifier(string val)
		: base(526, val)
	{
	}
}
