#nullable disable

using System.ComponentModel.DataAnnotations;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AspCoreFirstApp.Areas.Identity.Pages.Account
{
    // Scaffolded page, then simplified: no external login and no confirmation email in this project.
    // A Razor Page = view + controller of a single URL: OnGet answers GET, OnPostAsync answers POST.
    [AllowAnonymous]
    public class RegisterModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ICustomerAccountService customerAccounts,
        ILogger<RegisterModel> logger) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        // No Role and no CustomerId here: a user must not be able to choose them.
        public class InputModel
        {
            [Required(ErrorMessage = "L'email est obligatoire.")]
            [EmailAddress(ErrorMessage = "L'adresse email n'est pas valide.")]
            public string Email { get; set; }

            [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
            public string FullName { get; set; }

            [Required(ErrorMessage = "La ville est obligatoire.")]
            [StringLength(100, ErrorMessage = "La ville ne doit pas dépasser {1} caractères.")]
            public string City { get; set; }

            // The other rules (digit, uppercase) are in IdentityOptions, checked by CreateAsync.
            [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
            [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir entre {2} et {1} caractères.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "Les deux mots de passe sont différents.")]
            public string ConfirmPassword { get; set; }
        }

        public void OnGet(string returnUrl = null) => ReturnUrl = returnUrl;

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl ??= Url.Content("~/");
            if (!ModelState.IsValid)
                return Page();

            // Write 1 (IdentityDb): the account. CreateAsync hashes the password.
            var user = new ApplicationUser { UserName = Input.Email, Email = Input.Email, City = Input.City };
            var result = await userManager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }
            await userManager.AddToRoleAsync(user, Roles.Customer);

            // Write 2 (RentalDb): the customer. A failure does not block the registration:
            // the customer will be created at the first rental (question Q8).
            if (await customerAccounts.EnsureCustomerAsync(user.Id, Input.FullName) is null)
                logger.LogWarning("User {UserId} registered without customer", user.Id);

            await signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(returnUrl);   // LocalRedirect refuses other sites (open redirect)
        }
    }
}
