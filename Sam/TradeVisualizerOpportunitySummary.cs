using Westernpips.Shared;

namespace Sam;

public class TradeVisualizerOpportunitySummary : Bindable
{
	private int _OpportunitiesCount;

	private double _ProfitPt;

	private double _ProfitPerDealPt;

	private double _OpenSlippagePt;

	private double _CloseSlippagePt;

	private double _OpenExecutionTimeMs;

	private double _CloseExecutionTimeMs;

	private double openSlippageSum;

	private double closeSlippageSum;

	private double openExecutionTimeSum;

	private double closeExecutionTimeSum;

	public int OpportunitiesCount
	{
		get
		{
			return _OpportunitiesCount;
		}
		set
		{
			if (_OpportunitiesCount != value)
			{
				_OpportunitiesCount = value;
				OnPropertyChanged("OpportunitiesCount");
			}
		}
	}

	public double ProfitPt
	{
		get
		{
			return _ProfitPt;
		}
		set
		{
			if (_ProfitPt != value)
			{
				_ProfitPt = value;
				OnPropertyChanged("ProfitPt");
			}
		}
	}

	public double ProfitPerDealPt
	{
		get
		{
			return _ProfitPerDealPt;
		}
		set
		{
			if (_ProfitPerDealPt != value)
			{
				_ProfitPerDealPt = value;
				OnPropertyChanged("ProfitPerDealPt");
			}
		}
	}

	public double OpenSlippagePt
	{
		get
		{
			return _OpenSlippagePt;
		}
		set
		{
			if (_OpenSlippagePt != value)
			{
				_OpenSlippagePt = value;
				OnPropertyChanged("OpenSlippagePt");
			}
		}
	}

	public double CloseSlippagePt
	{
		get
		{
			return _CloseSlippagePt;
		}
		set
		{
			if (_CloseSlippagePt != value)
			{
				_CloseSlippagePt = value;
				OnPropertyChanged("CloseSlippagePt");
			}
		}
	}

	public double OpenExecutionTimeMs
	{
		get
		{
			return _OpenExecutionTimeMs;
		}
		set
		{
			if (_OpenExecutionTimeMs != value)
			{
				_OpenExecutionTimeMs = value;
				OnPropertyChanged("OpenExecutionTimeMs");
			}
		}
	}

	public double CloseExecutionTimeMs
	{
		get
		{
			return _CloseExecutionTimeMs;
		}
		set
		{
			if (_CloseExecutionTimeMs != value)
			{
				_CloseExecutionTimeMs = value;
				OnPropertyChanged("CloseExecutionTimeMs");
			}
		}
	}

	public void AddOpportunity(TradeVisualizerOpportunity opp)
	{
		OpportunitiesCount++;
		ProfitPt += opp.ProfitPt;
		openSlippageSum += opp.OpenSlippagePt;
		closeSlippageSum += opp.CloseSlippagePt;
		openExecutionTimeSum += opp.OpenExecutionTimeMs;
		closeExecutionTimeSum += opp.CloseExecutionTimeMs;
		OpenSlippagePt = openSlippageSum / (double)_OpportunitiesCount;
		CloseSlippagePt = closeSlippageSum / (double)_OpportunitiesCount;
		OpenExecutionTimeMs = openExecutionTimeSum / (double)_OpportunitiesCount;
		CloseExecutionTimeMs = closeExecutionTimeSum / (double)_OpportunitiesCount;
		ProfitPerDealPt = _ProfitPt / (double)_OpportunitiesCount;
	}
}
