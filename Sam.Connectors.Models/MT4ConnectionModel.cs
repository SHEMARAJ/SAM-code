using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.MT4 DLL")]
[ConnectionEditor(typeof(EditorMT4))]
public class MT4ConnectionModel : ConnectionModelBase
{
	private string _Server;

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

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is MT4ConnectionModel mT4ConnectionModel)
		{
			Server = mT4ConnectionModel.Server;
		}
	}
}
