using System;
using System.IO;
using System.Xml.Serialization;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.Latency;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegHidden;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.OneLegMulti;
using Westernpips.Private7.Cloud.Abstractions.Models.Strategies.TwoLegStandard;
using Sam.Helpers;
using Sam.Services;

namespace Sam.Models;

public class PresetModel
{
	private static readonly XmlSerializer _serializer = new XmlSerializer(typeof(PresetModel), new Type[1] { typeof(BaseModel) });

	public OpenOrderSettingsModelBase Open { get; set; }

	public CloseOrderSettingsModel Close { get; set; }

	public MainPresetSettings Main { get; set; }

	public AlgoLatencyModel AlgoLatency { get; set; }

	public AlgoOneLegMultiModel AlgoOneLegMulti { get; set; }

	public AlgoOneLegHiddenModel AlgoOneLegHidden { get; set; }

	public AlgoTwoLegStandardModel AlgoTwoLegStandard { get; set; }

	private static XmlSerializer Serializer => _serializer;

	public PresetModel()
	{
		Open = new OpenOrderSettingsModelBase();
		Close = new CloseOrderSettingsModel();
		Main = new MainPresetSettings();
	}

	public static PresetModel Load(string filename)
	{
		PresetModel result = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			result = Serializer.Deserialize(stream) as PresetModel;
		}
		catch
		{
		}
		return result;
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

	public static PresetModel FromTradeModel(TabModel tm)
	{
		return new PresetModel
		{
			Open = tm.Open,
			Close = tm.Close,
			Main = MainPresetSettings.From(tm),
			AlgoLatency = tm.AlgoLatency,
			AlgoOneLegMulti = tm.AlgoOneLegMulti,
			AlgoOneLegHidden = tm.AlgoOneLegHidden,
			AlgoTwoLegStandard = tm.AlgoTwoLegStandard
		};
	}

	public static void LoadDialog(TabModel tm)
	{
		string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".presets");
		try
		{
			Directory.CreateDirectory(text);
		}
		catch
		{
		}
		if (!string.IsNullOrEmpty(Global.LastPresetsFolder))
		{
			text = Global.LastPresetsFolder;
		}
		string text2 = Global.OpenFileDialog("Preset|*.preset", text);
		if (string.IsNullOrEmpty(text2))
		{
			return;
		}
		Global.LastPresetsFolder = Path.GetDirectoryName(text2);
		PresetModel presetModel = Load(text2);
		if (presetModel != null)
		{
			if (presetModel.Open != null)
			{
				tm.Open.CopyFrom(presetModel.Open);
			}
			if (presetModel.Close != null)
			{
				tm.Close.CopyFrom(presetModel.Close);
			}
			presetModel.Main?.To(tm);
			PropertyCopier.Copy(presetModel.AlgoTwoLegStandard, tm.AlgoTwoLegStandard);
			tm.AlgoOneLegMulti?.From(presetModel.AlgoOneLegMulti);
			tm.AlgoOneLegHidden?.From(presetModel.AlgoOneLegHidden);
			tm.AlgoLatency?.From(presetModel.AlgoLatency);
		}
	}

	public static void SaveDialog(TabModel tm)
	{
		string text = Path.Combine(Path.GetDirectoryName(AppContext.BaseDirectory), ".presets");
		try
		{
			Directory.CreateDirectory(text);
		}
		catch
		{
		}
		if (!string.IsNullOrEmpty(Global.LastPresetsFolder))
		{
			text = Global.LastPresetsFolder;
		}
		string text2 = Global.SaveFileDialog("Preset|*.preset", text);
		if (!string.IsNullOrEmpty(text2))
		{
			Global.LastPresetsFolder = Path.GetDirectoryName(text2);
			FromTradeModel(tm).Save(text2);
		}
	}
}
