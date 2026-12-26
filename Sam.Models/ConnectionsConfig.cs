using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using Westernpips.Api.Client.Enums;
using Sam.Connectors;
using Sam.Services;

namespace Sam.Models;

public class ConnectionsConfig : INotifyPropertyChanged
{
	public static readonly List<Type> ConnectorsSupported = (from t in typeof(ConnectionModelBase).Assembly.GetTypes()
		where typeof(ConnectionModelBase).IsAssignableFrom(t) && !t.IsAbstract
		select t).ToList();

	private static readonly object lockConfig = new object();

	private ObservableCollection<ConnectionModelBase> _Connections;

	private static XmlSerializer _serializer = new XmlSerializer(typeof(ConnectionsConfig), ConnectorsSupported.ToArray());

	public ObservableCollection<ConnectionModelBase> Connections
	{
		get
		{
			return _Connections;
		}
		set
		{
			if (_Connections != value)
			{
				_Connections = value;
				OnPropertyChanged("Connections");
			}
		}
	}

	private static XmlSerializer Serializer => _serializer;

	public event PropertyChangedEventHandler PropertyChanged;

	public ConnectionsConfig()
	{
		Connections = new ObservableCollection<ConnectionModelBase>();
	}

	protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = "")
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected virtual void OnPropertyChanged<TProperty>(Expression<Func<TProperty>> projection)
	{
		MemberExpression memberExpression = (MemberExpression)projection.Body;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(memberExpression.Member.Name));
	}

	public static string ConfigPathname()
	{
		return Path.Combine(AppContext.BaseDirectory, ".cfg", "connections.xml");
	}

	public static void SortConnections(ObservableCollection<ConnectionModelBase> connections)
	{
		if (connections == null || connections.Count < 2)
		{
			return;
		}
		List<ConnectionModelBase> list = connections.OrderBy((ConnectionModelBase c) => c.Name).ToList();
		connections.Clear();
		foreach (ConnectionModelBase item in list)
		{
			connections.Add(item);
		}
	}

	public static ConnectionsConfig Load()
	{
		return Load(ConfigPathname());
	}

	public static ConnectionsConfig Load(string filename)
	{
		ConnectionsConfig connectionsConfig = null;
		try
		{
			using FileStream stream = new FileStream(filename, FileMode.Open);
			connectionsConfig = Serializer.Deserialize(stream) as ConnectionsConfig;
		}
		catch
		{
			connectionsConfig = null;
		}
		if (connectionsConfig == null)
		{
			connectionsConfig = new ConnectionsConfig();
		}
		ConnectionsConfig connectionsConfig2 = connectionsConfig;
		if (connectionsConfig2.Connections == null)
		{
			ObservableCollection<ConnectionModelBase> observableCollection = (connectionsConfig2.Connections = new ObservableCollection<ConnectionModelBase>());
		}
		return connectionsConfig;
	}

	public void Save()
	{
		lock (lockConfig)
		{
			Save(ConfigPathname());
		}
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
			return;
		}
		try
		{
			Global.TrySendConfigFile(ConfigFileType.Connections, filename);
		}
		catch
		{
		}
	}
}
