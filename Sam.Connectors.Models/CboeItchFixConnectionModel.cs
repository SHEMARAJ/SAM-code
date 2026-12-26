using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.CboeItchFix")]
[ConnectionEditor(typeof(EditorCboeItchFix))]
public class CboeItchFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string CboeFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nBeginString=FIX.4.2\r\nConnectionType=initiator\r\nHeartBtInt=30\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/cboeitchfix.xml\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\n!SENDERSUBIDT!\r\n!SSLQ!";

	public CboeItchFixConnectionModel()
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
