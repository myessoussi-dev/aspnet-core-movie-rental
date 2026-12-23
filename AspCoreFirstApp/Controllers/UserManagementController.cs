using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UserManagementController(UserManager<ApplicationUser> userManager) : Controller
{
    // GET /UserManagement. UserManager is the service layer of Identity.
    public async Task<IActionResult> Index()
        => View(await userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserListItemVm(u.Email!, u.City, u.CustomerId))
            .ToListAsync());
}
