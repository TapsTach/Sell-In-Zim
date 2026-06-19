namespace SaleInZim.Domain.Users;

/// <summary>
/// System roles, ordered roughly by privilege. Owner has unrestricted access to their business;
/// staff roles (Manager, Cashier, StockClerk) are scoped to operational areas. See Module 02.
/// </summary>
public enum UserRole
{
    Owner = 1,
    Administrator = 2,
    Manager = 3,
    Cashier = 4,
    StockClerk = 5,
}
