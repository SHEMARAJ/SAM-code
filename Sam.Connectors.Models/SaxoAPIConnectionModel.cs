using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Saxo API")]
[ConnectionEditor(typeof(EditorSaxoAPI))]
public class SaxoAPIConnectionModel : ConnectionModelBase
{
	private string _AppKey;

	private string _AppSecret;

	private string _AuthenticationUrl;

	private string _OpenApiBaseUrl;

	private string _StreamingBaseUrl;

	public string AppKey
	{
		get
		{
			return _AppKey;
		}
		set
		{
			if (_AppKey != value)
			{
				_AppKey = value;
				OnPropertyChanged("AppKey");
			}
		}
	}

	public string AppSecret
	{
		get
		{
			return _AppSecret;
		}
		set
		{
			if (_AppSecret != value)
			{
				_AppSecret = value;
				OnPropertyChanged("AppSecret");
			}
		}
	}

	public string AuthenticationUrl
	{
		get
		{
			return _AuthenticationUrl;
		}
		set
		{
			if (_AuthenticationUrl != value)
			{
				_AuthenticationUrl = value;
				OnPropertyChanged("AuthenticationUrl");
			}
		}
	}

	public string OpenApiBaseUrl
	{
		get
		{
			return _OpenApiBaseUrl;
		}
		set
		{
			if (_OpenApiBaseUrl != value)
			{
				_OpenApiBaseUrl = value;
				OnPropertyChanged("OpenApiBaseUrl");
			}
		}
	}

	public string StreamingBaseUrl
	{
		get
		{
			return _StreamingBaseUrl;
		}
		set
		{
			if (_StreamingBaseUrl != value)
			{
				_StreamingBaseUrl = value;
				OnPropertyChanged("StreamingBaseUrl");
			}
		}
	}

	public SaxoAPIConnectionModel()
	{
		AuthenticationUrl = "https://live.logonvalidation.net";
		OpenApiBaseUrl = "https://gateway.saxobank.com/openapi";
		StreamingBaseUrl = "https://streaming.saxotrader.com/openapi";
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is SaxoAPIConnectionModel saxoAPIConnectionModel)
		{
			AppKey = saxoAPIConnectionModel.AppKey;
			AppSecret = saxoAPIConnectionModel.AppSecret;
			AuthenticationUrl = saxoAPIConnectionModel.AuthenticationUrl;
			OpenApiBaseUrl = saxoAPIConnectionModel.OpenApiBaseUrl;
			StreamingBaseUrl = saxoAPIConnectionModel.StreamingBaseUrl;
		}
	}
}
