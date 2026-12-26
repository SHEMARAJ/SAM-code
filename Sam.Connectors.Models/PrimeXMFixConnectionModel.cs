using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.PrimeXM FIX")]
[ConnectionEditor(typeof(EditorPrimeXmFix))]
public class PrimeXMFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string PrimeXmConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nHeartBtInt=20\r\nConnectionType=initiator\r\nReconnectInterval=5\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/primexmfix.xml\r\n\r\n[SESSION]\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nResetOnLogon=Y\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nResetOnLogon=N\r\n!SSLT!";

	public PrimeXMFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		HostQuote = "pxmdemouk.primexm.com";
		HostTrade = "pxmdemouk.primexm.com";
		TargetCompIdQuote = "XCD7";
		TargetCompIdTrade = "XCD7";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, PrimeXmConfig, this);
	}
}
