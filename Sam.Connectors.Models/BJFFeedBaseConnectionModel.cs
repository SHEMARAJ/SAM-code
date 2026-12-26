namespace Sam.Connectors.Models;

public abstract class BJFFeedBaseConnectionModel : ConnectionModelBase
{
	public string Server { get; set; }

	protected BJFFeedBaseConnectionModel(string name, string server)
	{
		Name = name;
		Server = server;
	}

	public virtual string GetBjfLogin()
	{
		return Login;
	}

	public abstract BJFFeedBaseConnectionModel CreateForClient();

	protected T CopyCredentialsTo<T>(T target) where T : BJFFeedBaseConnectionModel
	{
		target.Account = Account;
		target.Login = Login;
		target.Password = Password;
		return target;
	}
}
