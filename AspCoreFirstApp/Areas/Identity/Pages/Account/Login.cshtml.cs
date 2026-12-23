#nullable disable

using System.ComponentModel.DataAnnotations;
using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AspCoreFirstApp.Areas.Identity.Pages.Account
{
    // Scaffolded page, then simplified (no external login, no two-factor authentication).
    [AllowAnonymous]
    public class LoginModel(SignInManager<ApplicationUser> signInManager) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "L'email est obligatoire.")]
            [EmailAddress(ErrorMessage = "L'adresse email n'est pas valide.")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            public bool RememberMe { get; set; }
        }

        public void OnGet(string returnUrl = null) => ReturnUrl = returnUrl;

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl ??= Url.Content("~/");
            if (!ModelState.IsValid)
                return Page();

            // lockoutOnFailure: 5 wrong passwords block the account for 5 minutes (brute force).
            var result = await signInManager.PasswordSignInAsync(
                Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
                return LocalRedirect(returnUrl);

            // Same message for an unknown email and a wrong password: do not reveal which accounts exist.
            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Trop d'essais : compte bloqué pendant quelques minutes."
                : "Email ou mot de passe incorrect.");
            return Page();
        }
    }
}
