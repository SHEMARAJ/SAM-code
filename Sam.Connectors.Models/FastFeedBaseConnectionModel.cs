namespace Sam.Connectors.Models;

public abstract class FastFeedBaseConnectionModel : ConnectionModelBase
{
	private string _Host;

	private string _Broker;

	private int _Port;

	public string Host
	{
		get
		{
			return _Host;
		}
		set
		{
			if (_Host != value)
			{
				_Host = value;
				OnPropertyChanged("Host");
			}
		}
	}

	public string Broker
	{
		get
		{
			return _Broker;
		}
		set
		{
			if (_Broker != value)
			{
				_Broker = value;
				OnPropertyChanged("Broker");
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

	public FastFeedConnectionType FastFeedConnectionType { get; }

	protected FastFeedBaseConnectionModel(FastFeedConnectionType connectionType)
	{
		FastFeedConnectionType = connectionType;
	}

	public abstract FastFeedBaseConnectionModel CreateForClient();

	protected T CopyCredentialsTo<T>(T target) where T : FastFeedBaseConnectionModel
	{
		target.Account = Account;
		target.Login = Login;
		target.Password = Password;
		target.Host = Host;
		target.Port = Port;
		target.Broker = Broker;
		return target;
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is FastFeedBaseConnectionModel fastFeedBaseConnectionModel)
		{
			Host = fastFeedBaseConnectionModel.Host;
			Port = fastFeedBaseConnectionModel.Port;
			Broker = fastFeedBaseConnectionModel.Broker;
		}
	}
}
