using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.LMax FIX")]
[ConnectionEditor(typeof(EditorLMaxFix))]
public class LMaxFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string LMaxFixCofig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nConnectionType=initiator\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nHeartBtInt=20\r\n\r\n[SESSION]\r\nBeginString=FIX.4.4\r\nDataDictionary=.cfg/.dict/lmaxfix-market.xml\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSocketConnectHost=!HOSTQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nBeginString=FIX.4.4\r\nDataDictionary=.cfg/.dict/lmaxfix-trading.xml\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSocketConnectHost=!HOSTTRADE!\r\n!SSLT!";

	public LMaxFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		PortQuote = 443;
		PortTrade = 443;
		HostQuote = "fix-md.lmaxtrader.com";
		HostTrade = "fix.lmaxtrader.com";
		TargetCompIdQuote = "LMXBLM";
		TargetCompIdTrade = "LMXBL";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, LMaxFixCofig, this);
	}
}
