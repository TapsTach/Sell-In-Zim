using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;

namespace SaleInZim.Application.Features.Customers;

public static class UpdateCustomer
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

    public sealed record Result(Response? Response, bool NotFound = false);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(int id, Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (customer is null)
            {
                return new Result(null, NotFound: true);
            }

            customer.FullName = request.FullName.Trim();
            customer.Phone = request.Phone?.Trim();
            customer.Email = request.Email?.Trim();
            customer.Address = request.Address?.Trim();
            customer.Notes = request.Notes?.Trim();
            customer.IsCreditCustomer = request.IsCreditCustomer;

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.CustomerUpdated,
                UserAccountId = currentUser.UserId,
                Details = $"Updated customer {customer.FullName}.",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(new Response(
                customer.Id, customer.FullName, customer.Phone, customer.Email, customer.IsCreditCustomer));
        }
    }
}
