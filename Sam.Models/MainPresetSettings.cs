namespace Sam.Models;

public class MainPresetSettings
{
	public decimal Point { get; set; }

	public int Magic { get; set; }

	public int Slippage { get; set; }

	public bool Log { get; set; }

	public bool AllowOpenLong { get; set; }

	public bool AllowOpenShort { get; set; }

	public bool AllowView { get; set; }

	public bool SaveTicks { get; set; }

	public int SleepMs { get; set; }

	public MainPresetSettings()
	{
		Point = 0.00001m;
		Magic = 5;
		Slippage = 10;
		AllowOpenLong = true;
		AllowOpenShort = true;
		SleepMs = 1;
	}

	public static MainPresetSettings From(TabModel tm)
	{
		return new MainPresetSettings
		{
			Point = tm.Point,
			Magic = tm.Magic,
			Slippage = tm.Slippage,
			Log = tm.Log,
			AllowOpenLong = tm.AllowOpenLong,
			AllowOpenShort = tm.AllowOpenShort,
			AllowView = tm.AllowView,
			SaveTicks = tm.SaveTicks,
			SleepMs = tm.SleepMs
		};
	}

	public void To(TabModel tm)
	{
		tm.Point = Point;
		tm.Magic = Magic;
		tm.Slippage = Slippage;
		tm.Log = Log;
		tm.AllowOpenLong = AllowOpenLong;
		tm.AllowOpenShort = AllowOpenShort;
		tm.AllowView = AllowView;
		tm.SaveTicks = SaveTicks;
		tm.SleepMs = SleepMs;
	}
}
