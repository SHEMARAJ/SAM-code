using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.MT5 DLL")]
[ConnectionEditor(typeof(EditorMT5))]
public class MT5ConnectionModel : ConnectionModelBase
{
	private string _Srv;

	public string Srv
	{
		get
		{
			return _Srv;
		}
		set
		{
			if (_Srv != value)
			{
				_Srv = value;
				OnPropertyChanged("Srv");
			}
		}
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is MT5ConnectionModel mT5ConnectionModel)
		{
			Srv = mT5ConnectionModel.Srv;
		}
	}
}
