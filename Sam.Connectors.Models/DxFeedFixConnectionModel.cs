using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.DxFeed")]
[ConnectionEditor(typeof(EditorDxFeedFix))]
public class DxFeedFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string OgmFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.4\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/dxfeedfix.xml\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!";

	public DxFeedFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		HostQuote = "fix7.lon.dxfeed.com";
		HostTrade = "";
		TargetCompIdQuote = "";
		TargetCompIdTrade = "";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, OgmFixConfig, this);
	}
}
