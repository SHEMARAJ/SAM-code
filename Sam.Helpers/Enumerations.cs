using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Helpers;

public static class Enumerations
{
	public static OrderType FromBase(this OrderTypeBase val)
	{
		return val switch
		{
			OrderTypeBase.Market => OrderType.Market, 
			OrderTypeBase.Limit => OrderType.Limit, 
			_ => OrderType.Stop, 
		};
	}

	public static FillPolicy FromBase(this FillPolicyBase val)
	{
		return val switch
		{
			FillPolicyBase.FOK => FillPolicy.FOK, 
			FillPolicyBase.IOC => FillPolicy.IOC, 
			FillPolicyBase.FILL => FillPolicy.FILL, 
			_ => FillPolicy.ANY, 
		};
	}
}
