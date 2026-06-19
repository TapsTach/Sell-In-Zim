using Microsoft.Extensions.Logging;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Infrastructure.Email;

/// <summary>
/// Development implementation of the transactional email port: logs the message instead of
/// sending it. Replace with a real provider implementation for production.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("Email to {To} — {Subject}: {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
