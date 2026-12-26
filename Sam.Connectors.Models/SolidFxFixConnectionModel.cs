using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.SolidFxFix")]
[ConnectionEditor(typeof(EditorSolidFxFix))]
public class SolidFxFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string SolidFxConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.2\r\nConnectionType=initiator\r\nHeartBtInt=20\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/solidfxfix.xml\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nResetOnLogon=Y\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nResetOnLogon=Y\r\n!SSLT!";

	public SolidFxFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, SolidFxConfig, this);
	}
}
