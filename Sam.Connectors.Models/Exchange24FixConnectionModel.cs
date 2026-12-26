using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.24Exchange")]
[ConnectionEditor(typeof(Editor24ExchangeFix))]
public class Exchange24FixConnectionModel : FixBaseConnectionModel
{
	private static readonly string Ex24FixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/24exchangefix.xml\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!";

	public Exchange24FixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		HostQuote = "";
		HostTrade = "";
		TargetCompIdQuote = "";
		TargetCompIdTrade = "";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, Ex24FixConfig, this);
	}
}
