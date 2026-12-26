using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Fortex FIX")]
[ConnectionEditor(typeof(EditorFortexFix))]
public class FortexFixConnectionModel : FixBaseConnectionModel
{
	private static readonly string FortexFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nConnectionType=initiator\r\nHeartBtInt=20\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nDataDictionary=.cfg/.dict/fortexfix.xml\r\nUseDataDictionary=Y\r\nValidateIncomingMessage=N\r\nValidateUserDefinedFields=N\r\nValidateFieldsHaveValues=N\r\nValidateFieldsOutOfRange=N\r\nValidateFieldsOutOfOrder=N\r\nValidateUnorderedGroupFields=N\r\nValidateLengthAndChecksum=N\r\nAllowUnknownEnumValues=Y\r\nReconnectInterval=5\r\nResetOnDisconnect=Y\r\nResetSeqNumFlag=Y\r\nResetOnLogout=Y\r\nResetOnLogon=Y\r\nSendResetSeqNumFlag=Y\r\nContinueInitializationOnError=Y\r\nPrintIncoming=Y\r\nPrintOutgoing=Y\r\nPrintEvents=Y\r\nIgnorePossDupResendRequests=Y\r\n\r\n[SESSION]\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nBeginString=FIX.4.4\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\nMDEntryType=Y\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nBeginString=FIX.4.4\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\nMDEntryType=Y\r\n!SSLT!";

	public FortexFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		HostQuote = "FIXDIRECT1-QUOTE.FORTEX.COM";
		HostTrade = "FIXDIRECT1-TRADE.FORTEX.COM";
		TargetCompIdQuote = "FIXDIRECT1.FORTEX.COM";
		TargetCompIdTrade = "FIXDIRECT1.FORTEX.COM";
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, FortexFixConfig, this);
	}
}
