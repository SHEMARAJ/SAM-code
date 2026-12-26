using QuickFix.Fields;

namespace Sam.Connectors.Clients;

public sealed class OnBehalfOfCompId : StringField
{
	public OnBehalfOfCompId()
		: base(115)
	{
	}

	public OnBehalfOfCompId(string val)
		: base(115, val)
	{
	}
}
