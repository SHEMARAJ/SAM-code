using System;
using Sam.Helpers;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.FuturesUS")]
public class BJFFeedFuturesUSConnectionModel : BJFFeedBaseConnectionModel
{
	public BJFFeedFuturesUSConnectionModel()
		: base("Private7.FuturesUS", "185.95.19.32:7779")
	{
	}

	public override BJFFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new BJFFeedFuturesUSConnectionModel());
	}

	public override string GetBjfLogin()
	{
		if (!string.IsNullOrWhiteSpace(State.OptionsConfig.WPFeed.Login))
		{
			return BjfLoginHalper.GetBjfLogin(State.OptionsConfig.WPFeed.Login);
		}
		throw new ArgumentException("BJF datafeed can`t stast because of Datafeed username not set");
	}
}
