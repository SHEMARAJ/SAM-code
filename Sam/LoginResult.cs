using Westernpips.Api.Client.Enums;

namespace Sam;

public class LoginResult
{
	public ResponseStatus Status { get; set; }

	public string ClientIp { get; set; } = string.Empty;
}
