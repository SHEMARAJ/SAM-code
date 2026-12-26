using System.Collections.Generic;
using Sam.Editors;

namespace Sam.Connectors.Models;

[BrokerCode("Private7.Crypto")]
[ConnectionEditor(typeof(EditorCcxt))]
public class CcxtConnectionModel : ConnectionModelBase
{
	private string _ExchangeId;

	private CryptoTradeType _TradeType;

	private string _Secret2;

	private string _Uid;

	public List<CryptoTradeType> TradeTypesSource { get; set; }

	public string ExchangeId
	{
		get
		{
			return _ExchangeId;
		}
		set
		{
			if (_ExchangeId != value)
			{
				_ExchangeId = value;
				OnPropertyChanged("ExchangeId");
				OnPropertyChanged("IsPassphraseVisible");
				OnPropertyChanged("IsUidVisible");
				OnPropertyChanged("IsLoginVisible");
			}
		}
	}

	public CryptoTradeType TradeType
	{
		get
		{
			return _TradeType;
		}
		set
		{
			if (_TradeType != value)
			{
				_TradeType = value;
				OnPropertyChanged("TradeType");
			}
		}
	}

	public string Secret2
	{
		get
		{
			return _Secret2;
		}
		set
		{
			if (_Secret2 != value)
			{
				_Secret2 = value;
				OnPropertyChanged("Secret2");
			}
		}
	}

	public string Uid
	{
		get
		{
			return _Uid;
		}
		set
		{
			if (_Uid != value)
			{
				_Uid = value;
				OnPropertyChanged("Uid");
			}
		}
	}

	public bool IsPassphraseVisible => CcxtExchangeList.RequiresPassword(ExchangeId);

	public bool IsUidVisible => CcxtExchangeList.RequiresUid(ExchangeId);

	public bool IsLoginVisible => CcxtExchangeList.RequiresLogin(ExchangeId);

	public override void From(ConnectionModelBase other)
	{
		base.From(other);
		if (other is CcxtConnectionModel ccxtConnectionModel)
		{
			ExchangeId = ccxtConnectionModel.ExchangeId;
			TradeType = ccxtConnectionModel.TradeType;
			Secret2 = ccxtConnectionModel.Secret2;
			Uid = ccxtConnectionModel.Uid;
		}
	}

	public override string UIShortName()
	{
		if (!string.IsNullOrEmpty(Name))
		{
			return Name;
		}
		return CcxtExchangeList.DisplayName(ExchangeId);
	}
}
