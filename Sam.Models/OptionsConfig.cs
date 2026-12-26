using System;
using System.IO;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;

namespace Sam.Models;

public class OptionsConfig : BaseModel
{
	private WPFeedOptionsModel _WPFeed;

	private SmtpOptionsModel _Smtp;

	private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(OptionsConfig), new Type[2]
	{
		typeof(SmtpOptionsModel),
		typeof(BaseModel)
	});

	public WPFeedOptionsModel WPFeed
	{
		get
		{
			return _WPFeed;
		}
		set
		{
			if (_WPFeed != value)
			{
				_WPFeed = value;
				OnPropertyChanged("WPFeed");
			}
		}
	}

	public SmtpOptionsModel Smtp
	{
		get
		{
			return _Smtp;
		}
		set
		{
			if (_Smtp != value)
			{
				_Smtp = value;
				OnPropertyChanged("Smtp");
			}
		}
	}

	private static XmlSerializer Serializer => _serializer;

	public void From(OptionsConfig o)
	{
		Smtp = o.Smtp.Clone();
		WPFeed = o.WPFeed.Clone();
	}

	public OptionsConfig Clone()
	{
		OptionsConfig optionsConfig = new OptionsConfig();
		optionsConfig.From(this);
		return optionsConfig;
	}

	public static string ConfigPathname()
	{
		return Path.Combine(Path.Combine(AppContext.BaseDirectory, ".cfg"), "options.xml");
	}

	public static OptionsConfig Load()
	{
		return Load(ConfigPathname());
	}

	public static OptionsConfig Load(string filename)
	{
		OptionsConfig optionsConfig = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			optionsConfig = Serializer.Deserialize(stream) as OptionsConfig;
		}
		catch
		{
		}
		if (optionsConfig == null)
		{
			optionsConfig = new OptionsConfig();
		}
		OptionsConfig optionsConfig2 = optionsConfig;
		if (optionsConfig2.Smtp == null)
		{
			SmtpOptionsModel smtpOptionsModel = (optionsConfig2.Smtp = new SmtpOptionsModel());
		}
		optionsConfig2 = optionsConfig;
		if (optionsConfig2.WPFeed == null)
		{
			WPFeedOptionsModel wPFeedOptionsModel = (optionsConfig2.WPFeed = new WPFeedOptionsModel());
		}
		return optionsConfig;
	}

	public void Save()
	{
		Save(ConfigPathname());
	}

	public void Save(string filename)
	{
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Create);
			Serializer.Serialize(stream, this);
		}
		catch
		{
		}
	}
}
