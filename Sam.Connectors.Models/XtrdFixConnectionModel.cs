using Sam.Editors;
using Sam.Services;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.XTRD FIX")]
[ConnectionEditor(typeof(EditorXtrdFix))]
public class XtrdFixConnectionModel : FixBaseConnectionModel
{
	private string _ApiKey = string.Empty;

	private string _OrganizationId = string.Empty;

	private string _AccountId = string.Empty;

	private string _TradingAccountId = string.Empty;

	private static readonly string XtrdFixConfig = "[DEFAULT]\r\nFileStorePath=" + Global.PathLogsFix + "\r\n!LOGGING!\r\nConnectionType=initiator\r\nBeginString=FIX.4.4\r\nHeartBtInt=20\r\nStartTime=00:00:00\r\nEndTime=23:59:59\r\nUseDataDictionary=Y\r\nDataDictionary=.cfg/.dict/xtrdfix.xml\r\nReconnectInterval=5\r\nResetOnLogon=Y\r\n\r\n[SESSION]\r\nSessionQualifier=QUOTES\r\nSocketConnectHost=!HOSTQUOTE!\r\nSocketConnectPort=!PORTQUOTE!\r\nSenderCompID=!SENDERCOMPIDQUOTE!\r\nTargetCompID=!TARGETCOMPIDQUOTE!\r\n!SSLQ!\r\n\r\n[SESSION]\r\nSessionQualifier=TRADES\r\nSocketConnectHost=!HOSTTRADE!\r\nSocketConnectPort=!PORTTRADE!\r\nSenderCompID=!SENDERCOMPIDTRADE!\r\nTargetCompID=!TARGETCOMPIDTRADE!\r\n!SSLT!";

	public string ApiKey
	{
		get
		{
			return _ApiKey;
		}
		set
		{
			if (_ApiKey != value)
			{
				_ApiKey = value;
				OnPropertyChanged("ApiKey");
			}
		}
	}

	public string OrganizationId
	{
		get
		{
			return _OrganizationId;
		}
		set
		{
			if (_OrganizationId != value)
			{
				_OrganizationId = value;
				OnPropertyChanged("OrganizationId");
			}
		}
	}

	public string AccountId
	{
		get
		{
			return _AccountId;
		}
		set
		{
			if (_AccountId != value)
			{
				_AccountId = value;
				OnPropertyChanged("AccountId");
			}
		}
	}

	public string TradingAccountId
	{
		get
		{
			return _TradingAccountId;
		}
		set
		{
			if (_TradingAccountId != value)
			{
				_TradingAccountId = value;
				OnPropertyChanged("TradingAccountId");
			}
		}
	}

	public XtrdFixConnectionModel()
	{
		UseSSLQuote = false;
		UseSSLTrade = false;
		HostQuote = "";
		HostTrade = "";
		TargetCompIdQuote = "LivePrices";
		TargetCompIdTrade = "LiveOrders";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is XtrdFixConnectionModel xtrdFixConnectionModel)
		{
			ApiKey = xtrdFixConnectionModel.ApiKey;
			OrganizationId = xtrdFixConnectionModel.OrganizationId;
			AccountId = xtrdFixConnectionModel.AccountId;
			TradingAccountId = xtrdFixConnectionModel.TradingAccountId;
		}
	}

	public override string SaveConfig()
	{
		return FixBaseConnectionModel.SaveConfig(Name, XtrdFixConfig, this);
	}
}
