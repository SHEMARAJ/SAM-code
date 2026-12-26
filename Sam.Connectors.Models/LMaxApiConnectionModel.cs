using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.LMax API")]
[ConnectionEditor(typeof(EditorLMaxApi))]
public class LMaxApiConnectionModel : ConnectionModelBase
{
	private bool _Demo;

	private string _Url;

	public bool Demo
	{
		get
		{
			return _Demo;
		}
		set
		{
			if (_Demo != value)
			{
				_Demo = value;
				OnPropertyChanged("Demo");
			}
		}
	}

	public string Url
	{
		get
		{
			return _Url;
		}
		set
		{
			if (_Url != value)
			{
				_Url = value;
				OnPropertyChanged("Url");
			}
		}
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is LMaxApiConnectionModel lMaxApiConnectionModel)
		{
			Demo = lMaxApiConnectionModel.Demo;
			Url = lMaxApiConnectionModel.Url;
		}
	}
}
