using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Rithmic")]
[ConnectionEditor(typeof(EditorRithmic))]
public class RithmicConnectionModel : ConnectionModelBase
{
	private RithmicSystem _System;

	private RithmicGateway _GateWay;

	private bool _TradeSession;

	private bool _Logging;

	public RithmicSystem System
	{
		get
		{
			return _System;
		}
		set
		{
			if (_System != value)
			{
				_System = value;
				OnPropertyChanged("System");
			}
		}
	}

	public RithmicGateway GateWay
	{
		get
		{
			return _GateWay;
		}
		set
		{
			if (_GateWay != value)
			{
				_GateWay = value;
				OnPropertyChanged("GateWay");
			}
		}
	}

	public bool TradeSession
	{
		get
		{
			return _TradeSession;
		}
		set
		{
			if (_TradeSession != value)
			{
				_TradeSession = value;
				OnPropertyChanged("TradeSession");
			}
		}
	}

	public bool Logging
	{
		get
		{
			return _Logging;
		}
		set
		{
			if (_Logging != value)
			{
				_Logging = value;
				OnPropertyChanged("Logging");
			}
		}
	}

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is RithmicConnectionModel rithmicConnectionModel)
		{
			System = rithmicConnectionModel.System;
			GateWay = rithmicConnectionModel.GateWay;
			TradeSession = rithmicConnectionModel.TradeSession;
			Logging = rithmicConnectionModel.Logging;
		}
	}
}
