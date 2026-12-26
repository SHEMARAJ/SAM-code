using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.GCexFix")]
[ConnectionEditor(typeof(EditorGCexFix))]
public class GCexFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string FixCofig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nConnectionType=initiator\r\nReconnectInterval=5\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nHeartBtInt=30\r\nBeginString=FIX.4.4\r\nDataDictionary=.cfg/.dict/gcexfix.xml\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSocketConnectHost=!HOSTQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSocketConnectHost=!HOSTTRADE!\r\n!SSLT!";

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, FixCofig, this);
	}
}
