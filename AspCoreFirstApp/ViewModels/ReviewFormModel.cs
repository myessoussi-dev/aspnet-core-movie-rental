using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.ViewModels;

// Fields of the "Donner un avis" form. MongoDB checks nothing: these attributes are the only validation.
public class ReviewFormModel
{
    // int? : an empty field gives null, so [Required] can report it (an int would silently be 0).
    [Required(ErrorMessage = "La note est obligatoire.")]
    [Range(1, 5, ErrorMessage = "La note doit être comprise entre {1} et {2}.")]
    public int? Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Le commentaire ne doit pas dépasser {1} caractères.")]
    public string? Comment { get; set; }

    // Typed as "long, émouvant" and split into a list by the controller.
    [StringLength(200, ErrorMessage = "Les étiquettes ne doivent pas dépasser {1} caractères.")]
    public string? Tags { get; set; }
}
