using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Services;

public interface ICustomerAccountService
{
    // Customer of the user, created if it does not exist. null = it could not be created.
    Task<int?> EnsureCustomerAsync(string userId, string? displayName = null);
}

// Links an account (IdentityDb) to a customer (RentalDb): two databases, no common transaction (question Q8).
// Called at registration, then again before each rental: a failure at registration repairs itself.
public class CustomerAccountService(
    UserManager<ApplicationUser> users,
    ICustomerService customers,
    ILogger<CustomerAccountService> logger) : ICustomerAccountService
{
    private const int StandardMembershipId = 1;   // seeded in RentalDbContext
    private const int MaxNameLength = 100;        // Customer.Name

    public async Task<int?> EnsureCustomerAsync(string userId, string? displayName = null)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
            return null;
        if (user.CustomerId is not null)
            return user.CustomerId;

        // Never link to an existing customer with the same email: the email is not verified,
        // so anyone could register with the address of a customer and read their rentals.
        var name = string.IsNullOrWhiteSpace(displayName) ? user.Email! : displayName.Trim();
        if (name.Length > MaxNameLength)
            name = name[..MaxNameLength];

        int customerId;
        try
        {
            customerId = await customers.CreateAsync(name, user.Email, StandardMembershipId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Customer of user {UserId} could not be created", userId);
            return null;
        }

        try
        {
            user.CustomerId = customerId;
            // Checks ConcurrencyStamp: fails if another request linked a customer at the same time.
            var result = await users.UpdateAsync(user);
            if (result.Succeeded)
                return customerId;
            logger.LogWarning("User {UserId} could not be linked to customer {CustomerId}", userId, customerId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "User {UserId} could not be linked to customer {CustomerId}", userId, customerId);
        }

        await RemoveOrphanAsync(customerId);
        return null;
    }

    // Compensation: the customer was created but no account points to it.
    private async Task RemoveOrphanAsync(int customerId)
    {
        try
        {
            await customers.DeleteAsync(customerId);
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "Orphan customer {CustomerId} could not be deleted", customerId);
        }
    }
}
