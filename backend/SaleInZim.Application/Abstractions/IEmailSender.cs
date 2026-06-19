namespace SaleInZim.Application.Abstractions;

/// <summary>Transactional email port. Dev implementation in Infrastructure logs the message.</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}
