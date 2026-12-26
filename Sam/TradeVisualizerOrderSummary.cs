using Westernpips.Private7;
using Westernpips.Shared;

namespace Sam;

public class TradeVisualizerOrderSummary : Bindable
{
	private string _Name;

	private int _ConnectorNo;

	private int _OrdersCount;

	private double _CommissionPt;

	private double _ProfitPt;

	private double _NetProfitPt;

	private double _CommissionPercent;

	private double _ProfitPerDealPt;

	private double _NetProfitPerDeal;

	private double _OpenSlippagePt;

	private double _OpenSlippagePtMax;

	private double _CloseSlippagePt;

	private double _CloseSlippagePtMax;

	private double _OppOpenSlippagePt;

	private double _OppOpenSlippagePtMax;

	private double _OppCloseSlippagePt;

	private double _OppCloseSlippagePtMax;

	private double _OpenExecutionTimeMs;

	private double _OpenExecutionTimeMsMax;

	private double _CloseExecutionTimeMs;

	private double _CloseExecutionTimeMsMax;

	private double _OppOpenExecutionTimeMs;

	private double _OppOpenExecutionTimeMsMax;

	private double _OppCloseExecutionTimeMs;

	private double _OppCloseExecutionTimeMsMax;

	private double openSlippageSum;

	private double closeSlippageSum;

	private double oppOpenSlippageSum;

	private int oppOpenCount;

	private double oppCloseSlippageSum;

	private int oppCloseCount;

	private double openExecutionTimeSum;

	private double closeExecutionTimeSum;

	private double oppOpenExecutionTimeSum;

	private double oppCloseExecutionTimeSum;

	public string Name
	{
		get
		{
			return _Name;
		}
		set
		{
			if (_Name != value)
			{
				_Name = value;
				OnPropertyChanged("Name");
			}
		}
	}

	public int ConnectorNo
	{
		get
		{
			return _ConnectorNo;
		}
		set
		{
			if (_ConnectorNo != value)
			{
				_ConnectorNo = value;
				OnPropertyChanged("ConnectorNo");
			}
		}
	}

	public int OrdersCount
	{
		get
		{
			return _OrdersCount;
		}
		set
		{
			if (_OrdersCount != value)
			{
				_OrdersCount = value;
				OnPropertyChanged("OrdersCount");
			}
		}
	}

	public double CommissionPt
	{
		get
		{
			return _CommissionPt;
		}
		set
		{
			if (_CommissionPt != value)
			{
				_CommissionPt = value;
				OnPropertyChanged("CommissionPt");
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

	public double NetProfitPt
	{
		get
		{
			return _NetProfitPt;
		}
		set
		{
			if (_NetProfitPt != value)
			{
				_NetProfitPt = value;
				OnPropertyChanged("NetProfitPt");
			}
		}
	}

	public double CommissionPercent
	{
		get
		{
			return _CommissionPercent;
		}
		set
		{
			if (_CommissionPercent != value)
			{
				_CommissionPercent = value;
				OnPropertyChanged("CommissionPercent");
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

	public double NetProfitPerDeal
	{
		get
		{
			return _NetProfitPerDeal;
		}
		set
		{
			if (_NetProfitPerDeal != value)
			{
				_NetProfitPerDeal = value;
				OnPropertyChanged("NetProfitPerDeal");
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

	public double OpenSlippagePtMax
	{
		get
		{
			return _OpenSlippagePtMax;
		}
		set
		{
			if (_OpenSlippagePtMax != value)
			{
				_OpenSlippagePtMax = value;
				OnPropertyChanged("OpenSlippagePtMax");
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

	public double CloseSlippagePtMax
	{
		get
		{
			return _CloseSlippagePtMax;
		}
		set
		{
			if (_CloseSlippagePtMax != value)
			{
				_CloseSlippagePtMax = value;
				OnPropertyChanged("CloseSlippagePtMax");
			}
		}
	}

	public double OppOpenSlippagePt
	{
		get
		{
			return _OppOpenSlippagePt;
		}
		set
		{
			if (_OppOpenSlippagePt != value)
			{
				_OppOpenSlippagePt = value;
				OnPropertyChanged("OppOpenSlippagePt");
			}
		}
	}

	public double OppOpenSlippagePtMax
	{
		get
		{
			return _OppOpenSlippagePtMax;
		}
		set
		{
			if (_OppOpenSlippagePtMax != value)
			{
				_OppOpenSlippagePtMax = value;
				OnPropertyChanged("OppOpenSlippagePtMax");
			}
		}
	}

	public double OppCloseSlippagePt
	{
		get
		{
			return _OppCloseSlippagePt;
		}
		set
		{
			if (_OppCloseSlippagePt != value)
			{
				_OppCloseSlippagePt = value;
				OnPropertyChanged("OppCloseSlippagePt");
			}
		}
	}

	public double OppCloseSlippagePtMax
	{
		get
		{
			return _OppCloseSlippagePtMax;
		}
		set
		{
			if (_OppCloseSlippagePtMax != value)
			{
				_OppCloseSlippagePtMax = value;
				OnPropertyChanged("OppCloseSlippagePtMax");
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

	public double OpenExecutionTimeMsMax
	{
		get
		{
			return _OpenExecutionTimeMsMax;
		}
		set
		{
			if (_OpenExecutionTimeMsMax != value)
			{
				_OpenExecutionTimeMsMax = value;
				OnPropertyChanged("OpenExecutionTimeMsMax");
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

	public double CloseExecutionTimeMsMax
	{
		get
		{
			return _CloseExecutionTimeMsMax;
		}
		set
		{
			if (_CloseExecutionTimeMsMax != value)
			{
				_CloseExecutionTimeMsMax = value;
				OnPropertyChanged("CloseExecutionTimeMsMax");
			}
		}
	}

	public double OppOpenExecutionTimeMs
	{
		get
		{
			return _OppOpenExecutionTimeMs;
		}
		set
		{
			if (_OppOpenExecutionTimeMs != value)
			{
				_OppOpenExecutionTimeMs = value;
				OnPropertyChanged("OppOpenExecutionTimeMs");
			}
		}
	}

	public double OppOpenExecutionTimeMsMax
	{
		get
		{
			return _OppOpenExecutionTimeMsMax;
		}
		set
		{
			if (_OppOpenExecutionTimeMsMax != value)
			{
				_OppOpenExecutionTimeMsMax = value;
				OnPropertyChanged("OppOpenExecutionTimeMsMax");
			}
		}
	}

	public double OppCloseExecutionTimeMs
	{
		get
		{
			return _OppCloseExecutionTimeMs;
		}
		set
		{
			if (_OppCloseExecutionTimeMs != value)
			{
				_OppCloseExecutionTimeMs = value;
				OnPropertyChanged("OppCloseExecutionTimeMs");
			}
		}
	}

	public double OppCloseExecutionTimeMsMax
	{
		get
		{
			return _OppCloseExecutionTimeMsMax;
		}
		set
		{
			if (_OppCloseExecutionTimeMsMax != value)
			{
				_OppCloseExecutionTimeMsMax = value;
				OnPropertyChanged("OppCloseExecutionTimeMsMax");
			}
		}
	}

	public void AddOrder(TradeVisualizerOrder order)
	{
		OrdersCount++;
		if (order.OpenReason == OrderReason.OpportunityOpen)
		{
			oppOpenSlippageSum += order.OpenSlippagePt;
			oppOpenExecutionTimeSum += order.OpenExecutionTimeMs;
			oppOpenCount++;
			if ((double)order.OpenSlippagePt < OppOpenSlippagePtMax)
			{
				OppOpenSlippagePtMax = order.OpenSlippagePt;
			}
			if ((double)order.OpenExecutionTimeMs > OppOpenExecutionTimeMsMax)
			{
				OppOpenExecutionTimeMsMax = order.OpenExecutionTimeMs;
			}
			OppOpenSlippagePt = oppOpenSlippageSum / (double)oppOpenCount;
			OppOpenExecutionTimeMs = oppOpenExecutionTimeSum / (double)oppOpenCount;
		}
		else if (order.OpenReason == OrderReason.OpportunityClose)
		{
			oppCloseSlippageSum += order.OpenSlippagePt;
			oppCloseExecutionTimeSum += order.OpenExecutionTimeMs;
			oppCloseCount++;
			if ((double)order.OpenSlippagePt < OppCloseSlippagePtMax)
			{
				OppCloseSlippagePtMax = order.OpenSlippagePt;
			}
			if ((double)order.OpenExecutionTimeMs > OppCloseExecutionTimeMsMax)
			{
				OppCloseExecutionTimeMsMax = order.OpenExecutionTimeMs;
			}
			OppCloseSlippagePt = oppCloseSlippageSum / (double)oppCloseCount;
			OppCloseExecutionTimeMs = oppCloseExecutionTimeSum / (double)oppCloseCount;
		}
		if (order.CloseReason == OrderReason.OpportunityOpen)
		{
			oppOpenSlippageSum += order.CloseSlippagePt;
			oppOpenExecutionTimeSum += order.CloseExecutionTimeMs;
			oppOpenCount++;
			if ((double)order.CloseSlippagePt < OppOpenSlippagePtMax)
			{
				OppOpenSlippagePtMax = order.CloseSlippagePt;
			}
			if ((double)order.CloseExecutionTimeMs > OppOpenExecutionTimeMsMax)
			{
				OppOpenExecutionTimeMsMax = order.CloseExecutionTimeMs;
			}
			OppOpenSlippagePt = oppOpenSlippageSum / (double)oppOpenCount;
			OppOpenExecutionTimeMs = oppOpenExecutionTimeSum / (double)oppOpenCount;
		}
		else if (order.CloseReason == OrderReason.OpportunityClose)
		{
			oppCloseSlippageSum += order.CloseSlippagePt;
			oppCloseExecutionTimeSum += order.CloseExecutionTimeMs;
			oppCloseCount++;
			if ((double)order.CloseSlippagePt < OppCloseSlippagePtMax)
			{
				OppCloseSlippagePtMax = order.CloseSlippagePt;
			}
			if ((double)order.CloseExecutionTimeMs > OppCloseExecutionTimeMsMax)
			{
				OppCloseExecutionTimeMsMax = order.CloseExecutionTimeMs;
			}
			OppCloseSlippagePt = oppCloseSlippageSum / (double)oppCloseCount;
			OppCloseExecutionTimeMs = oppCloseExecutionTimeSum / (double)oppCloseCount;
		}
		CommissionPt += order.CommissionPt;
		ProfitPt += order.ProfitPtNormalized;
		openSlippageSum += order.OpenSlippagePt;
		closeSlippageSum += order.CloseSlippagePt;
		if ((double)order.OpenSlippagePt < OpenSlippagePtMax)
		{
			OpenSlippagePtMax = order.OpenSlippagePt;
		}
		if ((double)order.CloseSlippagePt < CloseSlippagePtMax)
		{
			CloseSlippagePtMax = order.CloseSlippagePt;
		}
		openExecutionTimeSum += order.OpenExecutionTimeMs;
		closeExecutionTimeSum += order.CloseExecutionTimeMs;
		if ((double)order.OpenExecutionTimeMs > OpenExecutionTimeMsMax)
		{
			OpenExecutionTimeMsMax = order.OpenExecutionTimeMs;
		}
		if ((double)order.CloseExecutionTimeMs > CloseExecutionTimeMsMax)
		{
			CloseExecutionTimeMsMax = order.CloseExecutionTimeMs;
		}
		OpenSlippagePt = openSlippageSum / (double)_OrdersCount;
		CloseSlippagePt = closeSlippageSum / (double)_OrdersCount;
		OpenExecutionTimeMs = openExecutionTimeSum / (double)_OrdersCount;
		CloseExecutionTimeMs = closeExecutionTimeSum / (double)_OrdersCount;
		NetProfitPt = _ProfitPt + _CommissionPt;
		if (ProfitPt > 0.0)
		{
			CommissionPercent = (int)(-100.0 * _CommissionPt / _ProfitPt);
		}
		else
		{
			CommissionPercent = 100.0;
		}
		ProfitPerDealPt = _ProfitPt / (double)_OrdersCount;
		NetProfitPerDeal = _NetProfitPt / (double)_OrdersCount;
	}
}
