using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Just2tradeFix")]
[ConnectionEditor(typeof(EditorJust2tradeFix))]
public class Just2tradeFixConnectionModel : FixBaseConnectionModel
{
	private bool _Netting = true;

	private static readonly string Just2tradeFixConfig = "[DEFAULT]\r\n            FileStorePath=" + Global.PathLogsFix + "\r\n            !LOGGING!\r\n            ConnectionType=initiator\r\n            ReconnectInterval=15\r\n            DataDictionary=.cfg/.dict/just2tradefix.xml\r\n            StartTime=00:00:00\r\n            EndTime=23:59:59\r\n            HeartBtInt=15\r\n\r\n            [SESSION]\r\n            BeginString=FIX.4.4\r\n            SenderCompID=!SENDERCOMPIDQUOTE!\r\n            !SENDERSUBIDQ!\r\n            TargetCompID=!TARGETCOMPIDQUOTE!\r\n            !USERNAMEQ!\r\n            !PASSWORDQ!\r\n            SocketConnectPort=!PORTQUOTE!\r\n            SocketConnectHost=!HOSTQUOTE!\r\n            !SSLQ!\r\n\r\n            [SESSION]\r\n            BeginString=FIX.4.4\r\n            SenderCompID=!SENDERCOMPIDTRADE!\r\n            !SENDERSUBIDT!\r\n            TargetCompID=!TARGETCOMPIDTRADE!\r\n            !USERNAMET!\r\n            !PASSWORDT!\r\n            SocketConnectPort=!PORTTRADE!\r\n            SocketConnectHost=!HOSTTRADE!\r\n            !SSLT!";

	public bool Netting
	{
		get
		{
			return _Netting;
		}
		set
		{
			if (_Netting != value)
			{
				_Netting = value;
				OnPropertyChanged("Netting");
			}
		}
	}

	public Just2tradeFixConnectionModel()
	{
		TradeSession = true;
		UseSSLQuote = false;
		UseSSLTrade = false;
		PortQuote = 22189;
		PortTrade = 22181;
		HostQuote = "51.81.125.222";
		HostTrade = "51.81.125.222";
		SenderCompIdQuote = "LimeQ";
		SenderCompIdTrade = "LimeT";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is Just2tradeFixConnectionModel just2tradeFixConnectionModel)
		{
			Netting = just2tradeFixConnectionModel.Netting;
		}
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, Just2tradeFixConfig, this);
	}
}
