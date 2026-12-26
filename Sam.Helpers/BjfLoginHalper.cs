using System;
using System.Security.Cryptography;
using System.Text;

namespace Sam.Helpers;

internal static class BjfLoginHalper
{
	public static string GetBjfLogin(string login)
	{
		string text = new Guid(MD5.HashData(Encoding.UTF8.GetBytes(login))).ToString("N");
		return "WP_" + text;
	}
}
