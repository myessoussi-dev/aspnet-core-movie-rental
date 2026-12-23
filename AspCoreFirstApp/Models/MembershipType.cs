using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.Models;

public class MembershipType
{
    public int Id { get; set; }

    // One attribute, two effects: form validation (ModelState) and column type nvarchar(50) NOT NULL.
    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    public int DiscountPercent { get; set; }
}
