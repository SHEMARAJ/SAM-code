using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.CboeFix")]
[ConnectionEditor(typeof(EditorCboeFix))]
public class CboeFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string CboeFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.2\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/cboefix.xml\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!";

	public CboeFixConnectionModel()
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
		return FixBaseConnectionModel.SaveConfig(Name, CboeFixConfig, this);
	}
}
