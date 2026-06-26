using System.ComponentModel.DataAnnotations;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Customers;

namespace SaleInZim.Application.Features.Customers;

public static class CreateCustomer
{
    public sealed record Request
    {
        [Required, MaxLength(200)]
        public required string FullName { get; init; }

        [MaxLength(50)]
        public string? Phone { get; init; }

        [EmailAddress, MaxLength(256)]
        public string? Email { get; init; }

        [MaxLength(500)]
        public string? Address { get; init; }

        [MaxLength(4000)]
        public string? Notes { get; init; }

        public bool IsCreditCustomer { get; init; }
    }

    public sealed record Response(
        int Id,
        string FullName,
        string? Phone,
        string? Email,
        bool IsCreditCustomer);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Response> HandleAsync(Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var customer = new Customer
            {
                FullName = request.FullName.Trim(),
                Phone = request.Phone?.Trim(),
                Email = request.Email?.Trim(),
                Address = request.Address?.Trim(),
                Notes = request.Notes?.Trim(),
                IsCreditCustomer = request.IsCreditCustomer,
                CreatedAtUtc = now,
            };
            db.Customers.Add(customer);

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.CustomerCreated,
                UserAccountId = currentUser.UserId,
                Details = $"Created customer {customer.FullName}.",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Response(
                customer.Id, customer.FullName, customer.Phone, customer.Email, customer.IsCreditCustomer);
        }
    }
}
