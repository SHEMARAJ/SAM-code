using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.MT5EA")]
[ConnectionEditor(typeof(EditorMT5EA))]
public class MT5EAConnectionModel : ConnectionModelBase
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

	public MT5EAConnectionModel()
	{
		Port = "8228";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is MT5EAConnectionModel mT5EAConnectionModel)
		{
			Port = mT5EAConnectionModel.Port;
		}
	}
}
