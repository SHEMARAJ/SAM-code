using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class SmtpOptionsModel : BaseModel
{
	private string _Server;

	private int _Port;

	private string _Sender;

	private string _Password;

	private bool _SSL;

	private string _Recipients;

	public string Server
	{
		get
		{
			return _Server;
		}
		set
		{
			if (_Server != value)
			{
				_Server = value;
				OnPropertyChanged("Server");
			}
		}
	}

	public int Port
	{
		get
		{
			return _Port;
		}
		set
		{
			if (_Port != value)
			{
				_Port = value;
				OnPropertyChanged("Port");
			}
		}
	}

	public string Sender
	{
		get
		{
			return _Sender;
		}
		set
		{
			if (_Sender != value)
			{
				_Sender = value;
				OnPropertyChanged("Sender");
			}
		}
	}

	public string Password
	{
		get
		{
			return _Password;
		}
		set
		{
			if (_Password != value)
			{
				_Password = value;
				OnPropertyChanged("Password");
			}
		}
	}

	public bool SSL
	{
		get
		{
			return _SSL;
		}
		set
		{
			if (_SSL != value)
			{
				_SSL = value;
				OnPropertyChanged("SSL");
			}
		}
	}

	public string Recipients
	{
		get
		{
			return _Recipients;
		}
		set
		{
			if (_Recipients != value)
			{
				_Recipients = value;
				OnPropertyChanged("Recipients");
			}
		}
	}

	public void From(SmtpOptionsModel o)
	{
		Server = o.Server;
		Port = o.Port;
		Sender = o.Sender;
		Password = o.Password;
		SSL = o.SSL;
		Recipients = o.Recipients;
	}

	public SmtpOptionsModel Clone()
	{
		SmtpOptionsModel smtpOptionsModel = new SmtpOptionsModel();
		smtpOptionsModel.From(this);
		return smtpOptionsModel;
	}
}
