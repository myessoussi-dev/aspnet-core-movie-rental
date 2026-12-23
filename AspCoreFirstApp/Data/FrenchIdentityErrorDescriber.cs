using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Data;

// Messages of Identity shown on the registration page.
public class FrenchIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), "Le mot de passe doit contenir un chiffre.");

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), "Le mot de passe doit contenir une majuscule.");

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), "Le mot de passe doit contenir une minuscule.");

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), $"Le mot de passe doit contenir au moins {length} caractères.");

    // UserName = Email in this project: one message is enough for both checks.
    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), "Un compte existe déjà avec cet email.");

    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), "Choisissez une autre adresse ou connectez-vous.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
