using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Integral FIX")]
[ConnectionEditor(typeof(EditorIntegralFix))]
public class IntegralFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string IntegralFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\nFileLogPath =.log\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/integralfix.xml\r\nResetOnLogon=Y\r\nSSLEnable=N\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SENDERSUBIDQ!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\n!SENDERSUBIDT!\r\n!SSLT!";

	public IntegralFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		TargetCompIdQuote = "QUOTES";
		TargetCompIdTrade = "TRADES";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, IntegralFixConfig, this);
	}
}
