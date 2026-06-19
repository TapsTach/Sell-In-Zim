namespace SaleInZim.Application.Abstractions;

/// <summary>
/// Thrown by an <see cref="IEmailSender"/> implementation to signal a HARD bounce — the address is
/// permanently undeliverable (unknown mailbox, blocked domain) rather than a transient failure. Dispatch
/// treats this distinctly from a generic exception: it suppresses the address (adds it to the suppression
/// list) and marks the item terminally rather than scheduling a retry.
/// </summary>
public sealed class BouncedEmailException(string address, string reasonCode, string? message = null)
    : Exception(message ?? $"Email to {address} hard-bounced ({reasonCode}).")
{
    public string Address { get; } = address;
    public string ReasonCode { get; } = reasonCode;
}
