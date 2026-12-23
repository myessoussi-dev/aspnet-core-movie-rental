using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Models;

// IdentityUser already has Id, UserName, Email, PasswordHash... (Spring Security: a UserDetails entity).
public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string City { get; set; } = "";

    // Logical reference to a Customer of RentalDb: SQL Server has no foreign key between two databases.
    // null = the customer is not created yet, it will be at the first rental.
    public int? CustomerId { get; set; }
}
