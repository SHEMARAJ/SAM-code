using Sam.Models;

namespace Sam.Helpers;

public class EMailMessage
{
	public SmtpOptionsModel Smtp { get; set; }

	public string Subject { get; set; }

	public string Message { get; set; }
}
