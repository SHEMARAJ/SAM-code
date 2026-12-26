using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.FastMatch ITCH")]
[ConnectionEditor(typeof(EditorFastMatch))]
public class FastMatchConnectionModel : ConnectionModelBase
{
	private string _IP;

	private int _Port;

	private FastMatchConnectionType _ConnectionType;

	public string IP
	{
		get
		{
			return _IP;
		}
		set
		{
			if (_IP != value)
			{
				_IP = value;
				OnPropertyChanged("IP");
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

	public FastMatchConnectionType ConnectionType
	{
		get
		{
			return _ConnectionType;
		}
		set
		{
			if (_ConnectionType != value)
			{
				_ConnectionType = value;
				OnPropertyChanged("ConnectionType");
			}
		}
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is FastMatchConnectionModel fastMatchConnectionModel)
		{
			Port = fastMatchConnectionModel.Port;
			IP = fastMatchConnectionModel.IP;
			ConnectionType = fastMatchConnectionModel.ConnectionType;
		}
	}
}
