using System.Net;
using System.Net.Mail;
using CajaIsp.Application.Auth;
using CajaIsp.Application.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CajaIsp.Infrastructure.Email;

/// <summary>Configuración SMTP (sección "Smtp" o variables <c>Smtp__*</c>). En desarrollo apunta a Mailpit.</summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool EnableSsl { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = "no-reply@cajaisp.local";
    public string FromName { get; set; } = "Caja ISP";
}

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var o = options.Value;
        using var message = new MailMessage
        {
            From = new MailAddress(o.From, o.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
        };
        message.To.Add(to);

        using var client = new SmtpClient(o.Host, o.Port) { EnableSsl = o.EnableSsl };
        if (!string.IsNullOrEmpty(o.Username))
            client.Credentials = new NetworkCredential(o.Username, o.Password);

        try
        {
            await client.SendMailAsync(message, ct);
        }
        catch (SmtpException ex)
        {
            // Sin el destinatario en el log: es un dato cifrado en BD.
            logger.LogError(ex, "No se pudo enviar el correo '{Asunto}' vía SMTP {Host}:{Port}", subject, o.Host, o.Port);
            throw new ExternalServiceUnavailableException("No se pudo enviar el correo. Intente nuevamente más tarde.", ex);
        }
    }
}
