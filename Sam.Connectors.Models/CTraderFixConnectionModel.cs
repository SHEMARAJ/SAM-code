using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.CTrader FIX")]
[ConnectionEditor(typeof(EditorCTraderFix))]
public class CTraderFixConnectionModel : FixBaseConnectionModel
{
	private bool _Netting = true;

	private static readonly string CTraderFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nConnectionType=initiator\r\nReconnectInterval=15\r\nDataDictionary=.cfg/.dict/ctraderfix.xml\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nHeartBtInt=30\r\n\r\n[SESSION]\r\nBeginString=FIX.4.4\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\n!SENDERSUBIDQ!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nTargetSubID=QUOTE\r\nSocketConnectPort=!PORTQUOTE!\r\nSocketConnectHost=!HOSTQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nBeginString=FIX.4.4\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\n!SENDERSUBIDT!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nTargetSubID=TRADE\r\nSocketConnectPort=!PORTTRADE!\r\nSocketConnectHost=!HOSTTRADE!\r\n!SSLT!";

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

	public CTraderFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		PortQuote = 5211;
		PortTrade = 5212;
		HostQuote = "h23.p.ctrader.com";
		HostTrade = "h23.p.ctrader.com";
		TargetCompIdQuote = "cServer";
		TargetCompIdTrade = "cServer";
		SenderCompIdTrade = "fxpro.";
		SenderCompIdQuote = "fxpro.";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is CTraderFixConnectionModel cTraderFixConnectionModel)
		{
			Netting = cTraderFixConnectionModel.Netting;
		}
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, CTraderFixConfig, this);
	}
}
