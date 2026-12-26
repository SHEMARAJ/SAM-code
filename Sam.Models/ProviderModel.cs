using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Serialization;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Connectors;
using Sam.Connectors.Clients;
using Sam.Connectors.Models;
using Sam.Helpers;
using Sam.Services;

namespace Sam.Models;

public class ProviderModel : BaseModel
{
	public const string UnknownName = "Unknown";

	private string _Name;

	private string _Symbol;

	private decimal _MinLot;

	private decimal _LotStep;

	private Color _BidColor;

	private int _BidWidth;

	private Color _AskColor;

	private int _AskWidth;

	private FillPolicy _Fill;

	private ProviderOrderType _OrderTypeOpen;

	private int _SlippagePtOpen;

	private int _LimitDistancePtOpen;

	private int _LimitLifeTimeMsOpen = 500;

	private ProviderOrderType _OrderTypeClose;

	private ProviderCloseDistanceMode _CloseDistanceMode;

	private int _SlippagePtClose;

	private int _LimitDistancePtClose;

	private int _LimitLifeTimeMsClose = 500;

	private string _TicksPath;

	private ProviderMode _Mode;

	private int _BacktestPosOpenExecutionMs;

	private int _BacktestPosCloseExecutionMs;

	private int _BacktestOppOpenExecutionMs;

	private int _BacktestOppCloseExecutionMs;

	private int _BacktestPosOpenSlippagePt;

	private int _BacktestPosCloseSlippagePt;

	private int _BacktestOppOpenSlippagePt;

	private int _BacktestOppCloseSlippagePt;

	private int _BacktestPosZeroOpenSlippagePercent;

	private int _BacktestPosZeroCloseSlippagePercent;

	private int _BacktestOppZeroOpenSlippagePercent;

	private int _BacktestOppZeroCloseSlippagePercent;

	private int _CommissionPt;

	private ProviderPlacedType _PlacedType;

	private int _Magic;

	private string _Comment;

	private bool _CloseIgnoreWrongSideSignal = true;

	private TpsCalculator _TpsCalculator = new TpsCalculator();

	private string _PingMs;

	private DateTime _Time;

	private decimal _Bid;

	private decimal _Ask;

	private string _ViewSpread;

	private DecimalMovingAverage spreadMA = new DecimalMovingAverage(100);

	private decimal _Volume;

	private decimal? _Balance;

	private ProviderMaxMinState _MaxMinState;

	private int _ViewNumber;

	private decimal _MultiLegOpenVolume;

	private decimal _MultiLegGap;

	private decimal _MultiLegProfit;

	private decimal _MultiLegOperationGap;

	private TabModel _Parent;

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

	public string Symbol
	{
		get
		{
			return _Symbol;
		}
		set
		{
			if (_Symbol != value)
			{
				_Symbol = value;
				OnPropertyChanged("Symbol");
			}
		}
	}

	public decimal MinLot
	{
		get
		{
			return _MinLot;
		}
		set
		{
			if (_MinLot != value)
			{
				_MinLot = value;
				OnPropertyChanged("MinLot");
			}
		}
	}

	public decimal LotStep
	{
		get
		{
			return _LotStep;
		}
		set
		{
			if (_LotStep != value)
			{
				_LotStep = value;
				OnPropertyChanged("LotStep");
			}
		}
	}

	public Color BidColor
	{
		get
		{
			return _BidColor;
		}
		set
		{
			if (_BidColor != value)
			{
				_BidColor = value;
				OnPropertyChanged("BidColor");
			}
		}
	}

	public int BidWidth
	{
		get
		{
			return _BidWidth;
		}
		set
		{
			if (_BidWidth != value)
			{
				_BidWidth = value;
				OnPropertyChanged("BidWidth");
			}
		}
	}

	public Color AskColor
	{
		get
		{
			return _AskColor;
		}
		set
		{
			if (_AskColor != value)
			{
				_AskColor = value;
				OnPropertyChanged("AskColor");
			}
		}
	}

	public int AskWidth
	{
		get
		{
			return _AskWidth;
		}
		set
		{
			if (_AskWidth != value)
			{
				_AskWidth = value;
				OnPropertyChanged("AskWidth");
			}
		}
	}

	public FillPolicy Fill
	{
		get
		{
			return _Fill;
		}
		set
		{
			if (_Fill != value)
			{
				_Fill = value;
				OnPropertyChanged("Fill");
			}
		}
	}

	public ProviderOrderType OrderTypeOpen
	{
		get
		{
			return _OrderTypeOpen;
		}
		set
		{
			if (_OrderTypeOpen != value)
			{
				_OrderTypeOpen = value;
				OnPropertyChanged("OrderTypeOpen");
			}
		}
	}

	public int SlippagePtOpen
	{
		get
		{
			return _SlippagePtOpen;
		}
		set
		{
			if (_SlippagePtOpen != value)
			{
				_SlippagePtOpen = value;
				OnPropertyChanged("SlippagePtOpen");
			}
		}
	}

	public int LimitDistancePtOpen
	{
		get
		{
			return _LimitDistancePtOpen;
		}
		set
		{
			if (_LimitDistancePtOpen != value)
			{
				_LimitDistancePtOpen = value;
				OnPropertyChanged("LimitDistancePtOpen");
			}
		}
	}

	public int LimitLifeTimeMsOpen
	{
		get
		{
			return _LimitLifeTimeMsOpen;
		}
		set
		{
			if (_LimitLifeTimeMsOpen != value)
			{
				_LimitLifeTimeMsOpen = value;
				OnPropertyChanged("LimitLifeTimeMsOpen");
			}
		}
	}

	public ProviderOrderType OrderTypeClose
	{
		get
		{
			return _OrderTypeClose;
		}
		set
		{
			if (_OrderTypeClose != value)
			{
				_OrderTypeClose = value;
				OnPropertyChanged("OrderTypeClose");
			}
		}
	}

	public ProviderCloseDistanceMode CloseDistanceMode
	{
		get
		{
			return _CloseDistanceMode;
		}
		set
		{
			if (_CloseDistanceMode != value)
			{
				_CloseDistanceMode = value;
				OnPropertyChanged("CloseDistanceMode");
			}
		}
	}

	public int SlippagePtClose
	{
		get
		{
			return _SlippagePtClose;
		}
		set
		{
			if (_SlippagePtClose != value)
			{
				_SlippagePtClose = value;
				OnPropertyChanged("SlippagePtClose");
			}
		}
	}

	public int LimitDistancePtClose
	{
		get
		{
			return _LimitDistancePtClose;
		}
		set
		{
			if (_LimitDistancePtClose != value)
			{
				_LimitDistancePtClose = value;
				OnPropertyChanged("LimitDistancePtClose");
			}
		}
	}

	public int LimitLifeTimeMsClose
	{
		get
		{
			return _LimitLifeTimeMsClose;
		}
		set
		{
			if (_LimitLifeTimeMsClose != value)
			{
				_LimitLifeTimeMsClose = value;
				OnPropertyChanged("LimitLifeTimeMsClose");
			}
		}
	}

	public string TicksPath
	{
		get
		{
			return _TicksPath;
		}
		set
		{
			if (_TicksPath != value)
			{
				_TicksPath = value;
				OnPropertyChanged("TicksPath");
			}
		}
	}

	public ProviderMode Mode
	{
		get
		{
			return _Mode;
		}
		set
		{
			if (_Mode != value)
			{
				_Mode = value;
				OnPropertyChanged("Mode");
			}
		}
	}

	public int BacktestPosOpenExecutionMs
	{
		get
		{
			return _BacktestPosOpenExecutionMs;
		}
		set
		{
			if (_BacktestPosOpenExecutionMs != value)
			{
				_BacktestPosOpenExecutionMs = value;
				OnPropertyChanged("BacktestPosOpenExecutionMs");
			}
		}
	}

	public int BacktestPosCloseExecutionMs
	{
		get
		{
			return _BacktestPosCloseExecutionMs;
		}
		set
		{
			if (_BacktestPosCloseExecutionMs != value)
			{
				_BacktestPosCloseExecutionMs = value;
				OnPropertyChanged("BacktestPosCloseExecutionMs");
			}
		}
	}

	public int BacktestOppOpenExecutionMs
	{
		get
		{
			return _BacktestOppOpenExecutionMs;
		}
		set
		{
			if (_BacktestOppOpenExecutionMs != value)
			{
				_BacktestOppOpenExecutionMs = value;
				OnPropertyChanged("BacktestOppOpenExecutionMs");
			}
		}
	}

	public int BacktestOppCloseExecutionMs
	{
		get
		{
			return _BacktestOppCloseExecutionMs;
		}
		set
		{
			if (_BacktestOppCloseExecutionMs != value)
			{
				_BacktestOppCloseExecutionMs = value;
				OnPropertyChanged("BacktestOppCloseExecutionMs");
			}
		}
	}

	public int BacktestPosOpenSlippagePt
	{
		get
		{
			return _BacktestPosOpenSlippagePt;
		}
		set
		{
			if (_BacktestPosOpenSlippagePt != value)
			{
				_BacktestPosOpenSlippagePt = value;
				OnPropertyChanged("BacktestPosOpenSlippagePt");
			}
		}
	}

	public int BacktestPosCloseSlippagePt
	{
		get
		{
			return _BacktestPosCloseSlippagePt;
		}
		set
		{
			if (_BacktestPosCloseSlippagePt != value)
			{
				_BacktestPosCloseSlippagePt = value;
				OnPropertyChanged("BacktestPosCloseSlippagePt");
			}
		}
	}

	public int BacktestOppOpenSlippagePt
	{
		get
		{
			return _BacktestOppOpenSlippagePt;
		}
		set
		{
			if (_BacktestOppOpenSlippagePt != value)
			{
				_BacktestOppOpenSlippagePt = value;
				OnPropertyChanged("BacktestOppOpenSlippagePt");
			}
		}
	}

	public int BacktestOppCloseSlippagePt
	{
		get
		{
			return _BacktestOppCloseSlippagePt;
		}
		set
		{
			if (_BacktestOppCloseSlippagePt != value)
			{
				_BacktestOppCloseSlippagePt = value;
				OnPropertyChanged("BacktestOppCloseSlippagePt");
			}
		}
	}

	public int BacktestPosZeroOpenSlippagePercent
	{
		get
		{
			return _BacktestPosZeroOpenSlippagePercent;
		}
		set
		{
			if (_BacktestPosZeroOpenSlippagePercent != value)
			{
				_BacktestPosZeroOpenSlippagePercent = value;
				OnPropertyChanged("BacktestPosZeroOpenSlippagePercent");
			}
		}
	}

	public int BacktestPosZeroCloseSlippagePercent
	{
		get
		{
			return _BacktestPosZeroCloseSlippagePercent;
		}
		set
		{
			if (_BacktestPosZeroCloseSlippagePercent != value)
			{
				_BacktestPosZeroCloseSlippagePercent = value;
				OnPropertyChanged("BacktestPosZeroCloseSlippagePercent");
			}
		}
	}

	public int BacktestOppZeroOpenSlippagePercent
	{
		get
		{
			return _BacktestOppZeroOpenSlippagePercent;
		}
		set
		{
			if (_BacktestOppZeroOpenSlippagePercent != value)
			{
				_BacktestOppZeroOpenSlippagePercent = value;
				OnPropertyChanged("BacktestOppZeroOpenSlippagePercent");
			}
		}
	}

	public int BacktestOppZeroCloseSlippagePercent
	{
		get
		{
			return _BacktestOppZeroCloseSlippagePercent;
		}
		set
		{
			if (_BacktestOppZeroCloseSlippagePercent != value)
			{
				_BacktestOppZeroCloseSlippagePercent = value;
				OnPropertyChanged("BacktestOppZeroCloseSlippagePercent");
			}
		}
	}

	public int CommissionPt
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

	public ProviderPlacedType PlacedType
	{
		get
		{
			return _PlacedType;
		}
		set
		{
			if (_PlacedType != value)
			{
				_PlacedType = value;
				OnPropertyChanged("PlacedType");
			}
		}
	}

	public int Magic
	{
		get
		{
			return _Magic;
		}
		set
		{
			if (_Magic != value)
			{
				_Magic = value;
				OnPropertyChanged("Magic");
			}
		}
	}

	public string Comment
	{
		get
		{
			return _Comment;
		}
		set
		{
			if (_Comment != value)
			{
				_Comment = value;
				OnPropertyChanged("Comment");
			}
		}
	}

	public bool CloseIgnoreWrongSideSignal
	{
		get
		{
			return _CloseIgnoreWrongSideSignal;
		}
		set
		{
			if (_CloseIgnoreWrongSideSignal != value)
			{
				_CloseIgnoreWrongSideSignal = value;
				OnPropertyChanged("CloseIgnoreWrongSideSignal");
			}
		}
	}

	[XmlIgnore]
	public TpsCalculator TpsCalculator
	{
		get
		{
			return _TpsCalculator;
		}
		set
		{
			if (_TpsCalculator != value)
			{
				_TpsCalculator = value;
				OnPropertyChanged("TpsCalculator");
			}
		}
	}

	[XmlIgnore]
	public string PingMs
	{
		get
		{
			return _PingMs;
		}
		set
		{
			if (_PingMs != value)
			{
				_PingMs = value;
				OnPropertyChanged("PingMs");
			}
		}
	}

	[XmlIgnore]
	public DateTime Time
	{
		get
		{
			return _Time;
		}
		set
		{
			if (_Time != value)
			{
				_Time = value;
				OnPropertyChanged("Time");
			}
		}
	}

	[XmlIgnore]
	public decimal Bid
	{
		get
		{
			return _Bid;
		}
		set
		{
			if (_Bid != value)
			{
				_Bid = value;
				OnPropertyChanged("Bid");
			}
		}
	}

	[XmlIgnore]
	public decimal Ask
	{
		get
		{
			return _Ask;
		}
		set
		{
			if (_Ask != value)
			{
				_Ask = value;
				OnPropertyChanged("Ask");
			}
		}
	}

	[XmlIgnore]
	public string ViewSpread
	{
		get
		{
			return _ViewSpread;
		}
		set
		{
			if (_ViewSpread != value)
			{
				_ViewSpread = value;
				OnPropertyChanged("ViewSpread");
			}
		}
	}

	[XmlIgnore]
	public decimal Volume
	{
		get
		{
			return _Volume;
		}
		set
		{
			if (_Volume != value)
			{
				_Volume = value;
				OnPropertyChanged("Volume");
			}
		}
	}

	[XmlIgnore]
	public decimal? Balance
	{
		get
		{
			return _Balance;
		}
		set
		{
			if (!(_Balance == value))
			{
				_Balance = value;
				OnPropertyChanged("Balance");
			}
		}
	}

	[XmlIgnore]
	public ProviderMaxMinState MaxMinState
	{
		get
		{
			return _MaxMinState;
		}
		set
		{
			if (_MaxMinState != value)
			{
				_MaxMinState = value;
				OnPropertyChanged("MaxMinState");
			}
		}
	}

	public int ViewNumber
	{
		get
		{
			return _ViewNumber;
		}
		set
		{
			if (_ViewNumber != value)
			{
				_ViewNumber = value;
				OnPropertyChanged("ViewNumber");
			}
		}
	}

	public decimal MultiLegOpenVolume
	{
		get
		{
			return _MultiLegOpenVolume;
		}
		set
		{
			if (_MultiLegOpenVolume != value)
			{
				_MultiLegOpenVolume = value;
				OnPropertyChanged("MultiLegOpenVolume");
			}
		}
	}

	[XmlIgnore]
	public decimal MultiLegGap
	{
		get
		{
			return _MultiLegGap;
		}
		set
		{
			if (_MultiLegGap != value)
			{
				_MultiLegGap = value;
				OnPropertyChanged("MultiLegGap");
			}
		}
	}

	[XmlIgnore]
	public decimal MultiLegProfit
	{
		get
		{
			return _MultiLegProfit;
		}
		set
		{
			if (_MultiLegProfit != value)
			{
				_MultiLegProfit = value;
				OnPropertyChanged("MultiLegProfit");
			}
		}
	}

	[XmlIgnore]
	public decimal MultiLegOperationGap
	{
		get
		{
			return _MultiLegOperationGap;
		}
		set
		{
			if (_MultiLegOperationGap != value)
			{
				_MultiLegOperationGap = value;
				OnPropertyChanged("MultiLegOperationGap");
			}
		}
	}

	[XmlIgnore]
	public TabModel Parent
	{
		get
		{
			return _Parent;
		}
		set
		{
			if (_Parent != value)
			{
				_Parent = value;
				OnPropertyChanged("Parent");
			}
		}
	}

	[XmlIgnore]
	public string CacheKey => Name;

	public ProviderModel()
	{
		Name = "Unknown";
		Symbol = "EURUSD";
		MultiLegOpenVolume = 0.01m;
		MinLot = 0.01m;
		LotStep = 0.01m;
		BidColor = Colors.Red;
		BidWidth = 1;
		AskColor = Colors.Blue;
		AskWidth = 1;
		Fill = FillPolicy.ANY;
	}

	public void EditFrom(ProviderModel other)
	{
		Name = other.Name;
		Symbol = other.Symbol;
		MinLot = other.MinLot;
		LotStep = other.LotStep;
		BidColor = other.BidColor;
		BidWidth = other.BidWidth;
		AskColor = other.AskColor;
		AskWidth = other.AskWidth;
		Mode = other.Mode;
		TicksPath = other.TicksPath;
		BacktestPosOpenExecutionMs = other.BacktestPosOpenExecutionMs;
		BacktestPosCloseExecutionMs = other.BacktestPosCloseExecutionMs;
		BacktestOppOpenExecutionMs = other.BacktestOppOpenExecutionMs;
		BacktestOppCloseExecutionMs = other.BacktestOppCloseExecutionMs;
		BacktestPosOpenSlippagePt = other.BacktestPosOpenSlippagePt;
		BacktestPosCloseSlippagePt = other.BacktestPosCloseSlippagePt;
		BacktestOppOpenSlippagePt = other.BacktestOppOpenSlippagePt;
		BacktestOppCloseSlippagePt = other.BacktestOppCloseSlippagePt;
		BacktestPosZeroOpenSlippagePercent = other.BacktestPosZeroOpenSlippagePercent;
		BacktestPosZeroCloseSlippagePercent = other.BacktestPosZeroCloseSlippagePercent;
		BacktestOppZeroOpenSlippagePercent = other.BacktestOppZeroOpenSlippagePercent;
		BacktestOppZeroCloseSlippagePercent = other.BacktestOppZeroCloseSlippagePercent;
		CommissionPt = other.CommissionPt;
		Fill = other.Fill;
		OrderTypeOpen = other.OrderTypeOpen;
		SlippagePtOpen = other.SlippagePtOpen;
		LimitDistancePtOpen = other.LimitDistancePtOpen;
		LimitLifeTimeMsOpen = other.LimitLifeTimeMsOpen;
		OrderTypeClose = other.OrderTypeClose;
		CloseDistanceMode = other.CloseDistanceMode;
		SlippagePtClose = other.SlippagePtClose;
		LimitDistancePtClose = other.LimitDistancePtClose;
		LimitLifeTimeMsClose = other.LimitLifeTimeMsClose;
		PlacedType = other.PlacedType;
		Magic = other.Magic;
		Comment = other.Comment;
		CloseIgnoreWrongSideSignal = other.CloseIgnoreWrongSideSignal;
	}

	public ProviderModel EditClone()
	{
		ProviderModel providerModel = new ProviderModel();
		providerModel.EditFrom(this);
		return providerModel;
	}

	public void CalculateTpsForNewTick()
	{
		TpsCalculator.Process();
		OnPropertyChanged("TpsCalculator");
	}

	public void CalculateViewSpread(decimal point)
	{
		int num = (int)((Ask - Bid) / point);
		decimal num2 = spreadMA.Process(num);
		ViewSpread = num + " | " + num2.ToString("F2", CultureInfo.InvariantCulture);
	}

	public void InitView()
	{
		spreadMA = new DecimalMovingAverage(100);
		Bid = 0m;
		Ask = 0m;
		ViewSpread = "";
		Time = DateTime.MinValue;
		Volume = 0m;
		Balance = null;
		TpsCalculator.Reset();
		PingMs = null;
	}

	public IConnector CreateConnector(Guid id, EventHandler<LogEventArgs> logMessage)
	{
		IConnector connector = CreateConnector(id, Name, logMessage, hiddenLogs: true, Symbol);
		AttachLimitExceeded(connector);
		return connector;
	}

	private void AttachLimitExceeded(IConnector connector)
	{
		if (connector != null)
		{
			connector.LimitExceeded -= OnConnectorLimitExceeded;
			connector.LimitExceeded += OnConnectorLimitExceeded;
		}
	}

	private void OnConnectorLimitExceeded(object sender, LimitExceededEventArgs e)
	{
		TabModel parent = Parent;
		if (parent == null || !parent.Started)
		{
			return;
		}
		Application current = Application.Current;
		Dispatcher val = ((current != null) ? ((DispatcherObject)current).Dispatcher : null);
		if (val == null)
		{
			return;
		}
		val.BeginInvoke((Delegate)(Action)(() =>
		{
			if (parent.Started && Application.Current?.MainWindow is MainWindow mainWindow)
			{
				mainWindow.StopOne(parent, wait: true);
			}
		}), Array.Empty<object>());
	}

	public static IConnector CreateConnector(Guid id, string name, EventHandler<LogEventArgs> logMessage, bool hiddenLogs, string symbolName)
	{
		IConnector connector = CreateConnector(id, name, hiddenLogs, symbolName);
		if (connector != null && logMessage != null)
		{
			connector.LogMessage += logMessage;
		}
		return connector;
	}

	private static IConnector CreateConnector(Guid id, string name, bool hiddenLogs, string symbolName)
	{
		ConnectionModelBase connectionModelBase = State.ConnectionsConfig.Connections.Union(State.FastFeeds).FirstOrDefault((ConnectionModelBase x) => x.Name == name);
		if (name == "Unknown")
		{
			connectionModelBase = null;
		}
		if (connectionModelBase != null && State.IsBrokerPresent(connectionModelBase.GetBrokerCode()))
		{
			if (connectionModelBase is BJFFeedBaseConnectionModel model)
			{
				return ConnectorsFactory.Current.CreateBJFFeed(id, model);
			}
			if (connectionModelBase is RemoteConnectionModel)
			{
				return ConnectorsFactory.Current.CreateRemoteConnector(id, name, symbolName);
			}
			if (connectionModelBase is GCexFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateGCexFix(id, connectionModelBase as GCexFixConnectionModel);
			}
			if (connectionModelBase is LMaxFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateLMaxFix(id, connectionModelBase as LMaxFixConnectionModel);
			}
			if (connectionModelBase is CTraderFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateCTraderFix(id, connectionModelBase as CTraderFixConnectionModel);
			}
			if (connectionModelBase is RithmicConnectionModel)
			{
				return ConnectorsFactory.Current.CreateRithmic(id, connectionModelBase as RithmicConnectionModel);
			}
			if (connectionModelBase is LMaxApiConnectionModel)
			{
				return ConnectorsFactory.Current.CreateLMaxApi(id, connectionModelBase as LMaxApiConnectionModel);
			}
			if (connectionModelBase is ActivFinConnectionModel)
			{
				return ConnectorsFactory.Current.CreateActivFin(id, connectionModelBase as ActivFinConnectionModel);
			}
			if (connectionModelBase is FastMatchConnectionModel)
			{
				return ConnectorsFactory.Current.CreateFastMatch(id, connectionModelBase as FastMatchConnectionModel);
			}
			if (connectionModelBase is FxcmFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateFxcmFix(id, connectionModelBase as FxcmFixConnectionModel);
			}
			if (connectionModelBase is XtrdFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateXtrdFix(id, connectionModelBase as XtrdFixConnectionModel);
			}
			if (connectionModelBase is FlexTradeFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateFlexTradeFix(id, connectionModelBase as FlexTradeFixConnectionModel);
			}
			if (connectionModelBase is GoldIMatrixFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateGoldIMatrixFix(id, connectionModelBase as GoldIMatrixFixConnectionModel);
			}
			if (connectionModelBase is MatchTradeFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateMatchTradeFix(id, connectionModelBase as MatchTradeFixConnectionModel);
			}
			if (connectionModelBase is PrimeXMFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreatePrimeXmFix(id, connectionModelBase as PrimeXMFixConnectionModel);
			}
			if (connectionModelBase is SolidFxFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateSolidFxFix(id, connectionModelBase as SolidFxFixConnectionModel);
			}
			if (connectionModelBase is MaxxTraderFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateMaxxTraderFix(id, connectionModelBase as MaxxTraderFixConnectionModel);
			}
			if (connectionModelBase is SpotexFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateSpotexFix(id, connectionModelBase as SpotexFixConnectionModel);
			}
			if (connectionModelBase is RoeFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateRoeFix(id, connectionModelBase as RoeFixConnectionModel);
			}
			if (connectionModelBase is FortexFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateFortexFix(id, connectionModelBase as FortexFixConnectionModel);
			}
			if (connectionModelBase is FxPigFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateFxPigFix(id, connectionModelBase as FxPigFixConnectionModel);
			}
			if (connectionModelBase is TraderMadeFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateTraderMadeFix(id, connectionModelBase as TraderMadeFixConnectionModel);
			}
			if (connectionModelBase is SaxoFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateSaxoFix(id, connectionModelBase as SaxoFixConnectionModel);
			}
			if (connectionModelBase is XenFinFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateXenFinFix(id, connectionModelBase as XenFinFixConnectionModel);
			}
			if (connectionModelBase is CelerFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateCelerFix(id, connectionModelBase as CelerFixConnectionModel);
			}
			if (connectionModelBase is IntegralFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateIntegralFix(id, connectionModelBase as IntegralFixConnectionModel);
			}
			if (connectionModelBase is ExanteFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateExanteFix(id, connectionModelBase as ExanteFixConnectionModel);
			}
			if (connectionModelBase is OgmFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateOgmFix(id, connectionModelBase as OgmFixConnectionModel);
			}
			if (connectionModelBase is OneZeroFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateOneZeroFix(id, connectionModelBase as OneZeroFixConnectionModel);
			}
			if (connectionModelBase is DxFeedFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateDxFeedFix(id, connectionModelBase as DxFeedFixConnectionModel);
			}
			if (connectionModelBase is EuronextFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateEuronextFix(id, connectionModelBase as EuronextFixConnectionModel);
			}
			if (connectionModelBase is Exchange24FixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateExchange24Fix(id, connectionModelBase as Exchange24FixConnectionModel);
			}
			if (connectionModelBase is CboeFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateCboeFix(id, connectionModelBase as CboeFixConnectionModel);
			}
			if (connectionModelBase is CboeItchFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateCboeItchFix(id, connectionModelBase as CboeItchFixConnectionModel);
			}
			if (connectionModelBase is CfhFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateCfhFix(id, connectionModelBase as CfhFixConnectionModel);
			}
			if (connectionModelBase is DukasFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateDukasFix(id, connectionModelBase as DukasFixConnectionModel);
			}
			if (connectionModelBase is MT4ConnectionModel)
			{
				return ConnectorsFactory.Current.CreateMetatrader4(id, connectionModelBase as MT4ConnectionModel, hiddenLogs);
			}
			if (connectionModelBase is MT4EAConnectionModel)
			{
				return ConnectorsFactory.Current.CreateMetatrader4EA(id, connectionModelBase as MT4EAConnectionModel, hiddenLogs);
			}
			if (connectionModelBase is MT5ConnectionModel)
			{
				return ConnectorsFactory.Current.CreateMetatrader5(id, connectionModelBase as MT5ConnectionModel, hiddenLogs);
			}
			if (connectionModelBase is MT5EAConnectionModel)
			{
				return ConnectorsFactory.Current.CreateMetatrader5EA(id, connectionModelBase as MT5EAConnectionModel, hiddenLogs);
			}
			if (connectionModelBase is FastFeedBaseConnectionModel model2)
			{
				return ConnectorsFactory.Current.CreateTcpV3Connection(id, model2);
			}
			if (connectionModelBase is CcxtConnectionModel model3)
			{
				return ConnectorsFactory.Current.CreateCcxt(id, model3);
			}
			if (connectionModelBase is Just2tradeFixConnectionModel)
			{
				return ConnectorsFactory.Current.CreateJust2tradeFix(id, connectionModelBase as Just2tradeFixConnectionModel);
			}
			return null;
		}
		return new ProxyConnector();
	}

	public string GetSymbolId()
	{
		ConnectionModelBase connectionModelBase = State.ConnectionsConfig.Connections.Union(State.FastFeeds).FirstOrDefault((ConnectionModelBase x) => x.Name == Name);
		if (connectionModelBase != null)
		{
			List<AllowedInstrument> allowedInstruments = State.GetAllowedInstruments(connectionModelBase.GetBrokerCode());
			if (allowedInstruments.Count > 0)
			{
				string symbol = (Symbol ?? string.Empty).Trim();
				AllowedInstrument allowedInstrument = allowedInstruments.FirstOrDefault((AllowedInstrument x) => string.Equals(x.Name, symbol, StringComparison.InvariantCultureIgnoreCase) || string.Equals(x.Id, symbol, StringComparison.InvariantCultureIgnoreCase));
				if (allowedInstrument != null)
				{
					return allowedInstrument.Id;
				}
				allowedInstrument = allowedInstruments.FirstOrDefault((AllowedInstrument x) => (!string.IsNullOrEmpty(x.Name) && x.Name.Contains(symbol, StringComparison.InvariantCultureIgnoreCase)) || (!string.IsNullOrEmpty(x.Id) && x.Id.Contains(symbol, StringComparison.InvariantCultureIgnoreCase)) || (!string.IsNullOrEmpty(symbol) && symbol.Contains(x.Name ?? string.Empty, StringComparison.InvariantCultureIgnoreCase)) || (!string.IsNullOrEmpty(symbol) && symbol.Contains(x.Id ?? string.Empty, StringComparison.InvariantCultureIgnoreCase)));
				if (allowedInstrument != null)
				{
					return allowedInstrument.Id;
				}
				return string.Empty;
			}
		}
		return Symbol;
	}
}
