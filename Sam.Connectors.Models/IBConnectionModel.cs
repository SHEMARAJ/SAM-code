using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.TWS")]
[ConnectionEditor(typeof(EditorIB))]
public class IBConnectionModel : ConnectionModelBase
{
	private int _Port;

	private string _IP;

	private int _ClientId;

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

	public int ClientId
	{
		get
		{
			return _ClientId;
		}
		set
		{
			if (_ClientId != value)
			{
				_ClientId = value;
				OnPropertyChanged("ClientId");
			}
		}
	}

	public IBConnectionModel()
	{
		IP = "127.0.0.1";
		Port = 7497;
		ClientId = 0;
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is IBConnectionModel iBConnectionModel)
		{
			Port = iBConnectionModel.Port;
			IP = iBConnectionModel.IP;
			ClientId = iBConnectionModel.ClientId;
		}
	}
}
