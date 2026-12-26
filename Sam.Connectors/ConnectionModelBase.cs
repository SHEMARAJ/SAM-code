using System;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Sam.Services;

namespace Sam.Connectors;

public abstract class ConnectionModelBase : INotifyPropertyChanged
{
	private string _Login;

	private string _Password;

	private string _Account;

	private string _Name;

	public string Login
	{
		get
		{
			return _Login;
		}
		set
		{
			if (_Login != value)
			{
				_Login = value;
				OnPropertyChanged("Login");
			}
		}
	}

	public string Password
	{
		get
		{
			return _Password;
		}
		set
		{
			if (_Password != value)
			{
				_Password = value;
				OnPropertyChanged("Password");
			}
		}
	}

	public string Account
	{
		get
		{
			return _Account;
		}
		set
		{
			if (_Account != value)
			{
				_Account = value;
				OnPropertyChanged("Account");
			}
		}
	}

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

	public string BrokerDisplayName => State.GetBrokerDisplayName(GetBrokerCode());

	public bool TradesDiscoveryEnabled => TradesDiscoveryDialog.Supported(this);

	public event PropertyChangedEventHandler PropertyChanged;

	public virtual string UIShortName()
	{
		return Login;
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

	public virtual void From(ConnectionModelBase other)
	{
		Login = other.Login;
		Password = other.Password;
		Account = other.Account;
		Name = other.Name;
	}

	public virtual string SaveConfig()
	{
		return null;
	}

	public static Type GetConnectionEditor(Type type)
	{
		if (type.GetCustomAttribute(typeof(ConnectionEditorAttribute)) is ConnectionEditorAttribute connectionEditorAttribute)
		{
			return connectionEditorAttribute.Type;
		}
		return null;
	}

	public static string GetBrokerCode(Type type)
	{
		if (type.GetCustomAttribute(typeof(BrokerCodeAttribute)) is BrokerCodeAttribute brokerCodeAttribute)
		{
			return brokerCodeAttribute.Code;
		}
		return "";
	}

	public static string GetBrokerCode(ConnectionModelBase cm)
	{
		return GetBrokerCode(cm.GetType());
	}

	public static Type GetConnectionEditor(ConnectionModelBase cm)
	{
		return GetConnectionEditor(cm.GetType());
	}

	public virtual string GetBrokerCode()
	{
		return GetBrokerCode(this);
	}
}
