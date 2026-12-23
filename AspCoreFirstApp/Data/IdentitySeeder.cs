using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Data;

// Creates the roles and the administrator at startup, only if they do not exist.
// Not HasData: the password must be hashed, and it must not be written in a migration.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        // No HTTP request at startup, so no scope: we create one to get the scoped services.
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Customer })
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));

        // User Secrets in development, environment variables (Admin__Email, Admin__Password) elsewhere.
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("Admin:Email or Admin:Password is not configured: no administrator was created");
            return;
        }

        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, City = "Tunis" };
            Check(await users.CreateAsync(admin, password));
            Check(await users.AddToRoleAsync(admin, Roles.Admin));
        }
    }

    // Identity returns errors instead of throwing: an ignored error would leave a site without administrator.
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
