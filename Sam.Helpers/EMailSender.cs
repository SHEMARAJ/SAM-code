using System.Net;
using System.Net.Mail;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Sam.Models;

namespace Sam.Helpers;

public static class EMailSender
{
	private static Channel<EMailMessage> _channel;

	private static CancellationTokenSource _cts;

	public static void Start()
	{
		_channel = Channel.CreateUnbounded<EMailMessage>();
		_cts = new CancellationTokenSource();
		ProcessQueueAsync(_cts.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task Push(string subject, string message, SmtpOptionsModel smtp)
	{
		EMailMessage item = new EMailMessage
		{
			Smtp = smtp,
			Subject = subject,
			Message = message
		};
		await _channel.Writer.WriteAsync(item).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task ProcessQueueAsync(CancellationToken cancellationToken)
	{
		_ = 2;
		try
		{
			await foreach (EMailMessage item in _channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				await SendAsync(item, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch
		{
		}
	}

	private static async Task SendAsync(EMailMessage msg, CancellationToken cancellationToken)
	{
		try
		{
			using SmtpClient smtpClient = new SmtpClient(msg.Smtp.Server, msg.Smtp.Port)
			{
				Credentials = new NetworkCredential(msg.Smtp.Sender, msg.Smtp.Password),
				EnableSsl = msg.Smtp.SSL,
				Timeout = 10000
			};
			using MailMessage mailMessage = new MailMessage(msg.Smtp.Sender, msg.Smtp.Recipients, msg.Subject, msg.Message);
			await smtpClient.SendMailAsync(mailMessage, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
	}

	public static async void Dispose()
	{
		if (_cts != null)
		{
			_channel.Writer.Complete();
			_cts.Cancel();
			_cts.Dispose();
			_cts = null;
			_channel = null;
		}
	}
}
