using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Xenfin FIX")]
[ConnectionEditor(typeof(EditorXenFinFix))]
public class XenFinFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string XenFinFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/xenfinfix.xml\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\n!SSLT!";

	public XenFinFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		TargetCompIdQuote = "QUOTES";
		TargetCompIdTrade = "TRADES";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, XenFinFixConfig, this);
	}
}
