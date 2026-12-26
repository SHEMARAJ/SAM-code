using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.TraderMade FIX")]
[ConnectionEditor(typeof(EditorTraderMadeFix))]
public class TraderMadeFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string TraderMadeFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/tradermadefix.xml\r\nValidateUserDefinedFields=N\r\nValidateIncomingMessage=Y\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!";

	public TraderMadeFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		TargetCompIdQuote = "QUOTES";
		TargetCompIdTrade = "TRADES";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, TraderMadeFixConfig, this);
	}
}
