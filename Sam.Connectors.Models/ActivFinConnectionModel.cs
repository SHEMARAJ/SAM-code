using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.ActivFinancial API")]
[ConnectionEditor(typeof(EditorActivFin))]
public class ActivFinConnectionModel : ConnectionModelBase
{
	private string _Url;

	private string _ServiceId;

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

	public string ServiceId
	{
		get
		{
			return _ServiceId;
		}
		set
		{
			if (_ServiceId != value)
			{
				_ServiceId = value;
				OnPropertyChanged("ServiceId");
			}
		}
	}

	public ActivFinConnectionModel()
	{
		Url = "ams://ip:port/ContentGateway:Service?rxCompression=Rdc";
		ServiceId = "activ-ld4";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is ActivFinConnectionModel activFinConnectionModel)
		{
			ServiceId = activFinConnectionModel.ServiceId;
			Url = activFinConnectionModel.Url;
		}
	}
}
