using System;
using System.IO;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class LoginConfig : BaseModel
{
	private bool _Agreed;

	private Language _Language;

	private string _LastUserName = "";

	private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(LoginConfig), new Type[1] { typeof(BaseModel) });

	public bool Agreed
	{
		get
		{
			return _Agreed;
		}
		set
		{
			if (_Agreed != value)
			{
				_Agreed = value;
				OnPropertyChanged("Agreed");
			}
		}
	}

	public Language Language
	{
		get
		{
			return _Language;
		}
		set
		{
			if (_Language != value)
			{
				_Language = value;
				OnPropertyChanged("Language");
			}
		}
	}

	public string LastUserName
	{
		get
		{
			return _LastUserName;
		}
		set
		{
			if (_LastUserName != value)
			{
				_LastUserName = value;
				OnPropertyChanged("LastUserName");
			}
		}
	}

	private static XmlSerializer Serializer => _serializer;

	private LoginConfig()
	{
	}

	public static string ConfigPathname()
	{
		return Path.Combine(Path.Combine(AppContext.BaseDirectory, ".cfg"), "login.xml");
	}

	public static LoginConfig Load()
	{
		string path = ConfigPathname();
		if (!File.Exists(path))
		{
			return new LoginConfig();
		}
		try
		{
			using FileStream stream = new FileStream(path, FileMode.Open);
			return (Serializer.Deserialize(stream) as LoginConfig) ?? new LoginConfig();
		}
		catch
		{
			return new LoginConfig();
		}
	}

	public void Save()
	{
		string path = ConfigPathname();
		try
		{
			using FileStream stream = new FileStream(path, FileMode.Create);
			Serializer.Serialize(stream, this);
		}
		catch
		{
		}
	}
}
