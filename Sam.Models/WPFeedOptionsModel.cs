using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class WPFeedOptionsModel : BaseModel
{
	private string _Login;

	private string _Password;

	public string Login
	{
		get
		{
			return _Login;
		}
		set
		{
			if (_Login != value)
			{
				_Login = value;
				OnPropertyChanged("Login");
			}
		}
	}

	public string Password
	{
		get
		{
			return _Password;
		}
		set
		{
			if (_Password != value)
			{
				_Password = value;
				OnPropertyChanged("Password");
			}
		}
	}

	public WPFeedOptionsModel()
	{
		Login = "";
		Password = "";
	}

	public void From(WPFeedOptionsModel o)
	{
		Login = o.Login;
		Password = o.Password;
	}

	public WPFeedOptionsModel Clone()
	{
		WPFeedOptionsModel wPFeedOptionsModel = new WPFeedOptionsModel();
		wPFeedOptionsModel.From(this);
		return wPFeedOptionsModel;
	}
}
