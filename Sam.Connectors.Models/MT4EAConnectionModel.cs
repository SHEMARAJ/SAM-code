using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.MT4EA")]
[ConnectionEditor(typeof(EditorMT4EA))]
public class MT4EAConnectionModel : ConnectionModelBase
{
	private string _Port;

	public string Port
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

	public MT4EAConnectionModel()
	{
		Port = "8222";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is MT4EAConnectionModel mT4EAConnectionModel)
		{
			Port = mT4EAConnectionModel.Port;
		}
	}
}
