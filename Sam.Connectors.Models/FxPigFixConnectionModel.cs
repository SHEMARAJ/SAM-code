using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.FXPIG FIX")]
[ConnectionEditor(typeof(EditorFxPigFix))]
public class FxPigFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string FxPigFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nDataDictionary=.cfg/.dict/fxpigfix.xml\r\nResetOnLogon=Y\r\nValidateFieldsHaveValues=N\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\n!SSLT!";

	public FxPigFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		TargetCompIdQuote = "QUOTES";
		TargetCompIdTrade = "TRADES";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, FxPigFixConfig, this);
	}
}
