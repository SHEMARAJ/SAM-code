using System;
using System.IO;
using System.Text;
using Sam.Services;

namespace Sam.Connectors;

public abstract class FixBaseConnectionModel : ConnectionModelBase
{
	private bool _UseLogging;

	private SSLFIXVersion _SSLVersion;

	private bool _UseSSLQuote;

	private bool _UseSSLTrade;

	private string _SenderSubIdQuote;

	private string _SenderSubIdTrade;

	private string _TargetSubIdQuote;

	private string _TargetSubIdTrade;

	private string _SenderCompIdQuote;

	private string _TargetCompIdQuote;

	private string _HostQuote;

	private int _PortQuote;

	private bool _TradeSession;

	private string _LoginTrade;

	private string _PasswordTrade;

	private string _SenderCompIdTrade;

	private string _TargetCompIdTrade;

	private string _HostTrade;

	private int _PortTrade;

	public bool UseLogging
	{
		get
		{
			return _UseLogging;
		}
		set
		{
			if (_UseLogging != value)
			{
				_UseLogging = value;
				OnPropertyChanged("UseLogging");
			}
		}
	}

	public SSLFIXVersion SSLVersion
	{
		get
		{
			return _SSLVersion;
		}
		set
		{
			if (_SSLVersion != value)
			{
				_SSLVersion = value;
				OnPropertyChanged("SSLVersion");
			}
		}
	}

	public bool UseSSLQuote
	{
		get
		{
			return _UseSSLQuote;
		}
		set
		{
			if (_UseSSLQuote != value)
			{
				_UseSSLQuote = value;
				OnPropertyChanged("UseSSLQuote");
			}
		}
	}

	public bool UseSSLTrade
	{
		get
		{
			return _UseSSLTrade;
		}
		set
		{
			if (_UseSSLTrade != value)
			{
				_UseSSLTrade = value;
				OnPropertyChanged("UseSSLTrade");
			}
		}
	}

	public string SenderSubIdQuote
	{
		get
		{
			return _SenderSubIdQuote;
		}
		set
		{
			if (_SenderSubIdQuote != value)
			{
				_SenderSubIdQuote = value;
				OnPropertyChanged("SenderSubIdQuote");
			}
		}
	}

	public string SenderSubIdTrade
	{
		get
		{
			return _SenderSubIdTrade;
		}
		set
		{
			if (_SenderSubIdTrade != value)
			{
				_SenderSubIdTrade = value;
				OnPropertyChanged("SenderSubIdTrade");
			}
		}
	}

	public string TargetSubIdQuote
	{
		get
		{
			return _TargetSubIdQuote;
		}
		set
		{
			if (_TargetSubIdQuote != value)
			{
				_TargetSubIdQuote = value;
				OnPropertyChanged("TargetSubIdQuote");
			}
		}
	}

	public string TargetSubIdTrade
	{
		get
		{
			return _TargetSubIdTrade;
		}
		set
		{
			if (_TargetSubIdTrade != value)
			{
				_TargetSubIdTrade = value;
				OnPropertyChanged("TargetSubIdTrade");
			}
		}
	}

	public string SenderCompIdQuote
	{
		get
		{
			return _SenderCompIdQuote;
		}
		set
		{
			if (_SenderCompIdQuote != value)
			{
				_SenderCompIdQuote = value;
				OnPropertyChanged("SenderCompIdQuote");
			}
		}
	}

	public string TargetCompIdQuote
	{
		get
		{
			return _TargetCompIdQuote;
		}
		set
		{
			if (_TargetCompIdQuote != value)
			{
				_TargetCompIdQuote = value;
				OnPropertyChanged("TargetCompIdQuote");
			}
		}
	}

	public string HostQuote
	{
		get
		{
			return _HostQuote;
		}
		set
		{
			if (_HostQuote != value)
			{
				_HostQuote = value;
				OnPropertyChanged("HostQuote");
			}
		}
	}

	public int PortQuote
	{
		get
		{
			return _PortQuote;
		}
		set
		{
			if (_PortQuote != value)
			{
				_PortQuote = value;
				OnPropertyChanged("PortQuote");
			}
		}
	}

	public bool TradeSession
	{
		get
		{
			return _TradeSession;
		}
		set
		{
			if (_TradeSession != value)
			{
				_TradeSession = value;
				OnPropertyChanged("TradeSession");
			}
		}
	}

	public string LoginTrade
	{
		get
		{
			return _LoginTrade;
		}
		set
		{
			if (_LoginTrade != value)
			{
				_LoginTrade = value;
				OnPropertyChanged("LoginTrade");
			}
		}
	}

	public string PasswordTrade
	{
		get
		{
			return _PasswordTrade;
		}
		set
		{
			if (_PasswordTrade != value)
			{
				_PasswordTrade = value;
				OnPropertyChanged("PasswordTrade");
			}
		}
	}

	public string SenderCompIdTrade
	{
		get
		{
			return _SenderCompIdTrade;
		}
		set
		{
			if (_SenderCompIdTrade != value)
			{
				_SenderCompIdTrade = value;
				OnPropertyChanged("SenderCompIdTrade");
			}
		}
	}

	public string TargetCompIdTrade
	{
		get
		{
			return _TargetCompIdTrade;
		}
		set
		{
			if (_TargetCompIdTrade != value)
			{
				_TargetCompIdTrade = value;
				OnPropertyChanged("TargetCompIdTrade");
			}
		}
	}

	public string HostTrade
	{
		get
		{
			return _HostTrade;
		}
		set
		{
			if (_HostTrade != value)
			{
				_HostTrade = value;
				OnPropertyChanged("HostTrade");
			}
		}
	}

	public int PortTrade
	{
		get
		{
			return _PortTrade;
		}
		set
		{
			if (_PortTrade != value)
			{
				_PortTrade = value;
				OnPropertyChanged("PortTrade");
			}
		}
	}

	protected FixBaseConnectionModel()
	{
		TradeSession = false;
		UseLogging = true;
		UseSSLQuote = true;
		UseSSLTrade = true;
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is FixBaseConnectionModel fixBaseConnectionModel)
		{
			UseSSLQuote = fixBaseConnectionModel.UseSSLQuote;
			UseSSLTrade = fixBaseConnectionModel.UseSSLTrade;
			SSLVersion = fixBaseConnectionModel.SSLVersion;
			UseLogging = fixBaseConnectionModel.UseLogging;
			TradeSession = fixBaseConnectionModel.TradeSession;
			SenderCompIdQuote = fixBaseConnectionModel.SenderCompIdQuote;
			TargetCompIdQuote = fixBaseConnectionModel.TargetCompIdQuote;
			HostQuote = fixBaseConnectionModel.HostQuote;
			PortQuote = fixBaseConnectionModel.PortQuote;
			SenderCompIdTrade = fixBaseConnectionModel.SenderCompIdTrade;
			TargetCompIdTrade = fixBaseConnectionModel.TargetCompIdTrade;
			HostTrade = fixBaseConnectionModel.HostTrade;
			PortTrade = fixBaseConnectionModel.PortTrade;
			SenderSubIdQuote = fixBaseConnectionModel.SenderSubIdQuote;
			TargetSubIdQuote = fixBaseConnectionModel.TargetSubIdQuote;
			SenderSubIdTrade = fixBaseConnectionModel.SenderSubIdTrade;
			TargetSubIdTrade = fixBaseConnectionModel.TargetSubIdTrade;
			LoginTrade = fixBaseConnectionModel.LoginTrade;
			PasswordTrade = fixBaseConnectionModel.PasswordTrade;
		}
	}

	protected static string SaveConfig(string connectionName, string fixCfgText, FixBaseConnectionModel model)
	{
		if (model.UseSSLQuote)
		{
			string text = "SSLEnable=Y\r\nSSLValidateCertificates=N\r\nCertificateVerifyLevel=0\r\nSSLCertificate=.cfg/.ssl/QuickFixn-TestClient.pfx\r\nSSLCertificatePassword=QuickFixn-TestClient\r\nSSLCACertificate =.cfg/.ssl/QuickFixn-TestCA.cer\r\n";
			if (model.SSLVersion != SSLFIXVersion.Default)
			{
				text = text + "SSLProtocols=" + model.SSLVersion.ToString() + "\r\n";
			}
			fixCfgText = fixCfgText.Replace("!SSLQ!", text);
		}
		else
		{
			fixCfgText = fixCfgText.Replace("!SSLQ!", "");
		}
		if (model.UseSSLTrade)
		{
			string text2 = "SSLEnable=Y\r\nSSLValidateCertificates=N\r\nCertificateVerifyLevel=0\r\nSSLCertificate=.cfg/.ssl/QuickFixn-TestClient.pfx\r\nSSLCertificatePassword=QuickFixn-TestClient\r\nSSLCACertificate =.cfg/.ssl/QuickFixn-TestCA.cer\r\n";
			if (model.SSLVersion != SSLFIXVersion.Default)
			{
				text2 = text2 + "SSLProtocols=" + model.SSLVersion.ToString() + "\r\n";
			}
			fixCfgText = fixCfgText.Replace("!SSLT!", text2);
		}
		else
		{
			fixCfgText = fixCfgText.Replace("!SSLT!", "");
		}
		fixCfgText = fixCfgText.Replace("!HOSTTRADE!", model.HostTrade);
		fixCfgText = fixCfgText.Replace("!PORTTRADE!", model.PortTrade.ToString());
		fixCfgText = fixCfgText.Replace("!TARGETCOMPIDTRADE!", model.TargetCompIdTrade);
		fixCfgText = fixCfgText.Replace("!SENDERCOMPIDTRADE!", model.SenderCompIdTrade);
		fixCfgText = fixCfgText.Replace("!HOSTQUOTE!", model.HostQuote);
		fixCfgText = fixCfgText.Replace("!PORTQUOTE!", model.PortQuote.ToString());
		fixCfgText = fixCfgText.Replace("!TARGETCOMPIDQUOTE!", model.TargetCompIdQuote);
		fixCfgText = fixCfgText.Replace("!SENDERCOMPIDQUOTE!", model.SenderCompIdQuote);
		if (!string.IsNullOrEmpty(model.SenderSubIdQuote))
		{
			fixCfgText = fixCfgText.Replace("!SENDERSUBIDQ!", "SenderSubID=" + model.SenderSubIdQuote);
		}
		if (!string.IsNullOrEmpty(model.SenderSubIdTrade))
		{
			fixCfgText = fixCfgText.Replace("!SENDERSUBIDT!", "SenderSubID=" + model.SenderSubIdTrade);
		}
		fixCfgText = ((!model.UseLogging) ? fixCfgText.Replace("!LOGGING!", "") : fixCfgText.Replace("!LOGGING!", "FileLogPath=" + Global.PathLogsFix));
		if (!model.TradeSession)
		{
			int num = fixCfgText.IndexOf("[SESSION]");
			if (num > 0)
			{
				num = fixCfgText.IndexOf("[SESSION]", num + 10);
				if (num > 0)
				{
					fixCfgText = fixCfgText.Substring(0, num);
				}
			}
		}
		string directoryName = Path.GetDirectoryName(AppContext.BaseDirectory);
		directoryName = Path.Combine(directoryName, ".cfg", ".fix");
		try
		{
			Directory.CreateDirectory(directoryName);
		}
		catch
		{
		}
		directoryName = Path.Combine(directoryName, connectionName.ToLower() + ".cfg");
		try
		{
			File.WriteAllBytes(directoryName, Encoding.UTF8.GetBytes(fixCfgText));
		}
		catch
		{
		}
		return directoryName;
	}
}
