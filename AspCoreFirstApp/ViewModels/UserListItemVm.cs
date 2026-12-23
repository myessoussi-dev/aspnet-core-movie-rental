namespace AspCoreFirstApp.ViewModels;

// Never send ApplicationUser to a view: it contains the password hash.
public record UserListItemVm(string Email, string City, int? CustomerId);
