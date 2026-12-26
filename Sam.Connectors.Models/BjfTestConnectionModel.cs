namespace Sam.Connectors.Models;

[BrokerCode("Private7.bjftest")]
public class BjfTestConnectionModel : BJFFeedBaseConnectionModel
{
	private readonly string brokerCodeAttribute;

	private string _DisplaySuffix = string.Empty;

	public string DisplaySuffix
	{
		get
		{
			return _DisplaySuffix;
		}
		set
		{
			if (_DisplaySuffix != value)
			{
				_DisplaySuffix = value;
				OnPropertyChanged("DisplaySuffix");
			}
		}
	}

	public BjfTestConnectionModel(string _brokerCodeAttribute)
		: base("Private7.bjftest", "185.95.19.32:7779")
	{
		DisplaySuffix = "bjftest";
		brokerCodeAttribute = _brokerCodeAttribute;
		Login = "WP_FUTURES_NY";
	}

	public BjfTestConnectionModel()
		: this("Private7.bjftest")
	{
	}

	public override BJFFeedBaseConnectionModel CreateForClient()
	{
		return CopyCredentialsTo(new BjfTestConnectionModel(brokerCodeAttribute));
	}

	public override string GetBrokerCode()
	{
		return brokerCodeAttribute;
	}

	public override string UIShortName()
	{
		return "WPFeed " + DisplaySuffix;
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is BjfTestConnectionModel bjfTestConnectionModel)
		{
			DisplaySuffix = bjfTestConnectionModel.DisplaySuffix;
			Server = bjfTestConnectionModel.Server;
		}
	}
}
