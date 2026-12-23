namespace AspCoreFirstApp.ViewModels;

// One row of the customer list: only the displayed columns (equivalent of a DTO projection in Spring Data).
public class CustomerListItemViewModel
{
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string MembershipName { get; set; } = "";
    public int DiscountPercent { get; set; }
}
