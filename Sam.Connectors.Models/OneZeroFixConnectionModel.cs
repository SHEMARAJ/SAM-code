using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.OneZero FIX")]
[ConnectionEditor(typeof(EditorOneZeroFix))]
public class OneZeroFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string OgmFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/onezerofix.xml\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\n!SSLT!";

	public OneZeroFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		HostQuote = "TS2LiveFix22.cfixtech.com";
		HostTrade = "TS2LiveFix22.cfixtech.com";
		TargetCompIdQuote = "LivePrices";
		TargetCompIdTrade = "LiveOrders";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, OgmFixConfig, this);
	}
}
