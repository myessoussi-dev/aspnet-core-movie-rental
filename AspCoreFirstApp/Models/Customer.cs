using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
    public string Name { get; set; } = "";

    // string? = optional (NULL column). [EmailAddress] only validates forms, the database does not check it.
    [EmailAddress(ErrorMessage = "L'adresse email n'est pas valide.")]
    public string? Email { get; set; }

    public int MembershipTypeId { get; set; }
    public MembershipType? MembershipType { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
