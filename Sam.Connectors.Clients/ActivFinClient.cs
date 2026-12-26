using System;
using System.Collections.Generic;
using System.Threading;
using ActivFinancial.ContentPlatform.ContentGatewayApi;
using ActivFinancial.ContentPlatform.ContentGatewayApi.ClientCallbacks;
using ActivFinancial.ContentPlatform.ContentGatewayApi.Common;
using ActivFinancial.ContentPlatform.ContentGatewayApi.Common.Detail;
using ActivFinancial.ContentPlatform.ContentGatewayApi.Reconnects;
using ActivFinancial.Middleware;
using ActivFinancial.Middleware.Application;
using ActivFinancial.Middleware.FieldTypes;
using ActivFinancial.Middleware.Service;
using ActivFinancial.Middleware.System;
using Westernpips.Private7;

namespace Sam.Connectors.Clients;

public class ActivFinClient(string login, string password, string serviceUrl, string serviceId) : ConnectorBase
{
	private class CommunicationCallback(ActivFinClient parent) : CommunicationCallbackAdapter
	{
		public override void OnConnect()
		{
			parent.loggedIn.Set();
			parent.OnLoggedIn();
		}

		public override void OnDisconnect()
		{
			parent.loggedIn.Reset();
			lock (parent.idToQuote)
			{
				parent.idToQuote.Clear();
			}
			parent.OnLoggedOut();
		}
	}

	private class RealTimeResponcesCallback(ContentGatewayClient client, ActivFinClient parent) : RealtimeResponsesCallbackAdapter
	{
		private readonly RecordUpdate recordUpdate = new RecordUpdate();

		private readonly ActivFinancial.ContentPlatform.ContentGatewayApi.FieldListValidator fieldListValidator = new ActivFinancial.ContentPlatform.ContentGatewayApi.FieldListValidator(client);

		public override void OnRecordUpdate(HeapMessage update)
		{
			if (RecordUpdateHelper.Deserialize(client, update, recordUpdate) != StatusCode.StatusCodeSuccess)
			{
				return;
			}
			try
			{
				ProcessBidAsk(recordUpdate.SymbolId.Symbol, recordUpdate.FieldData);
			}
			catch
			{
			}
		}

		public override void OnGetEqualResponse(HeapMessage response)
		{
			if (!ContentGatewayClient.IsValidResponse(response))
			{
				return;
			}
			GetEqual.ResponseParameters responseParameters = new GetEqual.ResponseParameters();
			if (ContentGatewayClient.Equal.Deserialize(client, response, responseParameters) != StatusCode.StatusCodeSuccess)
			{
				return;
			}
			foreach (ResponseBlock responseBlock in responseParameters.ResponseBlockList)
			{
				if (responseBlock.IsValidResponse())
				{
					try
					{
						ProcessBidAsk(responseBlock.ResponseKey.Symbol, responseBlock.FieldData);
					}
					catch
					{
					}
				}
			}
		}

		private decimal GetField(int id)
		{
			ActivFinancial.ContentPlatform.ContentGatewayApi.Common.Detail.FieldListValidator.Field field = fieldListValidator.GetField(id);
			if (field != null && field.FieldStatus == 0)
			{
				field.GetActivFieldType<TRational>(6, out var t);
				if (t != null)
				{
					return (decimal)t.Value.Double;
				}
			}
			return 0m;
		}

		private void ProcessBidAsk(string smb, FieldData fd)
		{
			fieldListValidator.Initialize(fd);
			decimal field = GetField(0);
			decimal field2 = GetField(5);
			if (!(field > 0m) && !(field2 > 0m))
			{
				return;
			}
			TickEventArgs e = null;
			lock (parent.idToQuote)
			{
				e = parent.idToQuote[smb];
			}
			if (e != null)
			{
				if (field > 0m)
				{
					e.Bid = field;
				}
				if (field2 > 0m)
				{
					e.Ask = field2;
				}
				decimal num = ((e.Ask > 0m) ? (e.Bid / e.Ask) : 0m);
				if (num >= 0.3m && num <= 3m)
				{
					parent.OnTick(e);
				}
			}
		}
	}

	private readonly ManualResetEvent loggedIn = new ManualResetEvent(initialState: false);

	private readonly Dictionary<string, TickEventArgs> idToQuote = new Dictionary<string, TickEventArgs>();

	private ContentGatewayClient client;

	private readonly List<OrderInformation> orders = new List<OrderInformation>();

	public override bool ValidateConfig(out string erorrMessage)
	{
		erorrMessage = string.Empty;
		return true;
	}

	public override string ViewId()
	{
		return "ACTIVFIN " + login;
	}

	public override void Start()
	{
		Stop(wait: true);
		loggedIn.Reset();
		client = new ContentGatewayClient(new ActivApplication(new Settings()))
		{
			CommunicationCallback = new CommunicationCallback(this)
		};
		client.RealtimeResponsesCallback = new RealTimeResponcesCallback(client, this);
		client.Application.StartThread();
		try
		{
			ConnectParameters connectParameters = new ConnectParameters();
			ServiceInstance serviceInstance = new ServiceInstance("Service.ContentGateway", serviceUrl, serviceId);
			connectParameters.ServiceId = serviceInstance.ServiceId;
			connectParameters.Url = serviceInstance.ServiceAccessPointList[0].Url;
			connectParameters.UserId = login;
			connectParameters.Password = password;
			connectParameters.ApplicationId = "ACTIV";
			client.ReconnectPolicy = new ReconnectPolicyRetry(connectParameters, 0, 5000);
			StatusCode statusCode = client.Connect(connectParameters, 30000);
			if (statusCode != StatusCode.StatusCodeSuccess)
			{
				OnLogError(ViewId() + " " + statusCode);
				return;
			}
			loggedIn.Set();
			OnLoggedIn();
		}
		catch (Exception ex)
		{
			OnLogError(ViewId() + " " + ex.Message);
		}
	}

	public override void Stop(bool wait)
	{
		if (client != null)
		{
			try
			{
				client.Application.PostDiesToThreads();
			}
			catch
			{
			}
		}
		client = null;
	}

	public override bool IsLoggedIn()
	{
		return loggedIn.WaitOne(0);
	}

	public override void Subscribe(string symbol, string id)
	{
		lock (idToQuote)
		{
			if (client != null && !idToQuote.ContainsKey(id))
			{
				TickEventArgs value = new TickEventArgs
				{
					Symbol = symbol,
					SymbolId = id
				};
				idToQuote[id] = value;
				GetEqual.RequestParameters requestParameters = new GetEqual.RequestParameters();
				RequestBlock requestBlock = new RequestBlock();
				requestBlock.FieldIdList.Add(0);
				requestBlock.FieldIdList.Add(5);
				requestParameters.RequestBlockList.Add(requestBlock);
				requestParameters.SymbolIdList.Add(new ActivFinancial.ContentPlatform.ContentGatewayApi.Common.SymbolId(0, symbol));
				requestParameters.SubscribeParameters.Type = SubscribeParameters.TypeEnum.TypeFull;
				ContentGatewayClient.Equal.PostRequest(client, RequestId.GenerateEmptyRequestId(), requestParameters);
			}
		}
	}

	public override void Unsubscribe(string symbol, string id)
	{
		lock (idToQuote)
		{
			if (client != null && idToQuote.ContainsKey(id))
			{
				client.UnsubscribeAll();
			}
		}
	}

	public override List<OrderInformation> GetOrders(string symbol, int magic, int track)
	{
		return orders;
	}

	public override OrderOpenResult Open(OrderOpenRequest request)
	{
		return new OrderOpenResult
		{
			Error = "Not implemented"
		};
	}

	public override OrderModifyResult Modify(OrderModifyRequest request)
	{
		return new OrderModifyResult
		{
			Error = "Not implemented"
		};
	}

	public override OrderCloseResult Close(OrderCloseRequest request)
	{
		return new OrderCloseResult
		{
			Error = "Not implemented"
		};
	}

	public override bool OrderDelete(OrderDeleteRequest request)
	{
		return false;
	}
}
