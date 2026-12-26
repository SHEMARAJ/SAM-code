using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Saxo FIX")]
[ConnectionEditor(typeof(EditorSaxoFix))]
public class SaxoFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string SaxoFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nConnectionType=initiator\r\nHeartBtInt=20\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nDataDictionary=.cfg/.dict/saxofix43.xml\r\nValidateUserDefinedFields=N\r\nValidateFieldsHaveValues=N\r\nValidateFieldsOutOfOrder=N\r\nValidateUnorderedGroupFields=N\r\nValidateLengthAndChecksum=N\r\nReconnectInterval=5\r\nResetOnDisconnect=Y\r\nResetSeqNumFlag=Y\r\nSendResetSeqNumFlag=Y\r\nContinueInitializationOnError=Y\r\nPrintIncoming=Y\r\nPrintOutgoing=Y\r\nPrintEvents=Y\r\nIgnorePossDupResendRequests=Y\r\nSSLValidateCertificates=N\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTE\r\nResetOnLogon=Y\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nBeginString=FIX.4.4\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nMDEntryType=Y\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADE\r\nResetOnLogon=N\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nBeginString=FIX.4.4\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nMDEntryType=Y\r\n!SSLT!";

	public SaxoFixConnectionModel()
	{
		TargetCompIdQuote = "LivePrices";
		TargetCompIdTrade = "LiveOrders";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, SaxoFixConfig, this);
	}
}
