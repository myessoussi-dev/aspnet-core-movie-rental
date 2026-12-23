namespace AspCoreFirstApp.Models;

// Constants: a typo in [Authorize(Roles = "Admn")] would compile and lock everybody out.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
