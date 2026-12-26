using System;
using System.Threading;
using Westernpips.Private7;
using Westernpips.Private7.Cloud.Abstractions.Models;
using Sam.Connectors;
using Sam.Models;

namespace Sam.Tabs.TradeTabs.Controllers;

public class ExecutionControl(bool enabled, int executionThresholdMs, int maxExecutionsCountAboveThreshold, int maxConsecutiveExecutionsCountAboveThreshold, Guid connectorId)
{
	private int executionsCountAboveThreshold;

	private int consecutiveExecutionsCountAboveThreshold;

	private bool canOpen = true;

	private bool externalProvider;

	private string externalProviderName;

	private string externalProviderSymbol;

	private double externalProviderLot;

	private int externalProviderPeriod;

	private DateTime lastExternalCheckTime = DateTime.MinValue;

	private IConnector externalConnector;

	private EventHandler<LogEventArgs> externalLogMessage;

	public event EventHandler Blocked;

	public event EventHandler ExternalBlocked;

	public event EventHandler ExternalUnblocked;

	public ExecutionControl(ExecutionControlModel ecm, Guid connectorId)
		: this(ecm.Enabled, ecm.ExecutionThresholdMs, ecm.MaxExecutionsCountAboveThreshold, ecm.MaxConsecutiveExecutionsCountAboveThreshold, connectorId)
	{
	}

	public void StartExternalProvider(string name, EventHandler<LogEventArgs> logMessage, string symbol, double lot, int period)
	{
		if (enabled)
		{
			externalProvider = true;
			externalProviderName = name;
			externalProviderSymbol = symbol;
			externalProviderLot = lot;
			externalProviderPeriod = period;
			externalLogMessage = logMessage;
			externalConnector = ProviderModel.CreateConnector(connectorId, externalProviderName, logMessage, hiddenLogs: false, externalProviderSymbol);
		}
	}

	public void StopExternalProvider(Guid tabId)
	{
		if (externalConnector != null)
		{
			ConnectorsFactory.Current.Release(externalConnector, externalProviderName, externalLogMessage);
			externalConnector = null;
			externalLogMessage = null;
		}
	}

	public void ProcessExternalProvider(FillPolicy fill, ManualResetEvent cancelToken)
	{
		if (externalConnector == null || !externalConnector.IsLoggedIn())
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		if (!((utcNow - lastExternalCheckTime).TotalSeconds >= (double)externalProviderPeriod))
		{
			return;
		}
		lastExternalCheckTime = utcNow;
		OrderOpenResult orderOpenResult = externalConnector.Open(new OrderOpenRequest
		{
			Fill = fill,
			CancelToken = cancelToken,
			Symbol = externalProviderSymbol,
			Price = 0m,
			Lot = (decimal)externalProviderLot,
			Side = OrderSide.Buy,
			Slippage = 10,
			Type = OrderType.Market,
			Digits = 1
		});
		if (!string.IsNullOrEmpty(orderOpenResult.Error))
		{
			return;
		}
		double totalMilliseconds = orderOpenResult.ExecutionTime.TotalMilliseconds;
		OrderCloseResult orderCloseResult = externalConnector.Close(new OrderCloseRequest
		{
			Fill = fill,
			CancelToken = cancelToken,
			Symbol = externalProviderSymbol,
			OrderId = orderOpenResult.Id,
			Price = 0m,
			Volume = (decimal)externalProviderLot,
			Side = OrderSide.Buy,
			Slippage = 10,
			Type = OrderType.Market,
			Digits = 1
		});
		if (!string.IsNullOrEmpty(orderCloseResult.Error))
		{
			return;
		}
		double totalMilliseconds2 = orderCloseResult.ExecutionTime.TotalMilliseconds;
		if (Math.Max(totalMilliseconds, totalMilliseconds2) >= (double)executionThresholdMs)
		{
			if (canOpen)
			{
				canOpen = false;
				ExternalBlocked?.Invoke(this, EventArgs.Empty);
			}
		}
		else if (!canOpen)
		{
			canOpen = true;
			ExternalUnblocked?.Invoke(this, EventArgs.Empty);
		}
	}

	public bool CanOpen()
	{
		return canOpen;
	}

	public void RegisterExecutionTime(int executionTimeMs)
	{
		if (!enabled || !canOpen || externalProvider || executionThresholdMs <= 0 || (maxExecutionsCountAboveThreshold <= 0 && maxConsecutiveExecutionsCountAboveThreshold <= 0))
		{
			return;
		}
		if (executionTimeMs >= executionThresholdMs)
		{
			consecutiveExecutionsCountAboveThreshold++;
			executionsCountAboveThreshold++;
			if ((maxExecutionsCountAboveThreshold > 0 && executionsCountAboveThreshold >= maxExecutionsCountAboveThreshold) || (maxConsecutiveExecutionsCountAboveThreshold > 0 && consecutiveExecutionsCountAboveThreshold >= maxConsecutiveExecutionsCountAboveThreshold))
			{
				canOpen = false;
				Blocked?.Invoke(this, EventArgs.Empty);
			}
		}
		else
		{
			consecutiveExecutionsCountAboveThreshold = 0;
		}
	}
}
