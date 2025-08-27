using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersController(ApplicationDbContext db, UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // List all users
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.ToListAsync();
        var userViewModels = new List<UserViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var profile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
            
            userViewModels.Add(new UserViewModel
            {
                User = user,
                Profile = profile,
                Roles = roles.ToList(),
                EnrollmentCount = await _db.Enrollments.CountAsync(e => e.UserId == user.Id),
                CourseCount = await _db.Courses.CountAsync(c => c.InstructorId == user.Id)
            });
        }

        return View(userViewModels.OrderBy(u => u.User.Email));
    }

    // View user details
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);
        var profile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        var enrollments = await _db.Enrollments.Include(e => e.Course).Where(e => e.UserId == user.Id).ToListAsync();
        var courses = await _db.Courses.Where(c => c.InstructorId == user.Id).ToListAsync();

        var viewModel = new UserDetailsViewModel
        {
            User = user,
            Profile = profile,
            Roles = roles.ToList(),
            Enrollments = enrollments,
            Courses = courses
        };

        return View(viewModel);
    }

    // Manage user roles
    public async Task<IActionResult> ManageRoles(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var userRoles = await _userManager.GetRolesAsync(user);
        var allRoles = await _roleManager.Roles.ToListAsync();

        var viewModel = new ManageRolesViewModel
        {
            User = user,
            UserRoles = userRoles.ToList(),
            AllRoles = allRoles.Select(r => new RoleViewModel
            {
                RoleName = r.Name!,
                IsSelected = userRoles.Contains(r.Name!)
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManageRoles(string id, List<string> selectedRoles)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var userRoles = await _userManager.GetRolesAsync(user);

        // Remove user from all current roles
        var removeResult = await _userManager.RemoveFromRolesAsync(user, userRoles);
        if (!removeResult.Succeeded)
        {
            TempData["ToastMessage"] = "Failed to update user roles.";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(ManageRoles), new { id });
        }

        // Add user to selected roles
        if (selectedRoles?.Any() == true)
        {
            var addResult = await _userManager.AddToRolesAsync(user, selectedRoles);
            if (!addResult.Succeeded)
            {
                TempData["ToastMessage"] = "Failed to assign new roles.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ManageRoles), new { id });
            }
        }

        TempData["ToastMessage"] = $"Successfully updated roles for {user.Email}";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Delete user
    public async Task<IActionResult> Delete(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        // Prevent admin from deleting themselves
        var currentUserId = _userManager.GetUserId(User);
        if (user.Id == currentUserId)
        {
            TempData["ToastMessage"] = "You cannot delete your own account!";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        var roles = await _userManager.GetRolesAsync(user);
        var profile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);

        var viewModel = new UserViewModel
        {
            User = user,
            Profile = profile,
            Roles = roles.ToList()
        };

        return View(viewModel);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        // Prevent admin from deleting themselves
        var currentUserId = _userManager.GetUserId(User);
        if (user.Id == currentUserId)
        {
            TempData["ToastMessage"] = "You cannot delete your own account!";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            TempData["ToastMessage"] = $"User {user.Email} deleted successfully";
            TempData["ToastType"] = "success";
        }
        else
        {
            TempData["ToastMessage"] = "Failed to delete user";
            TempData["ToastType"] = "error";
        }

        return RedirectToAction(nameof(Index));
    }
}

// View Models for User Management
public class UserViewModel
{
    public IdentityUser User { get; set; } = null!;
    public UserProfile? Profile { get; set; }
    public List<string> Roles { get; set; } = new();
    public int EnrollmentCount { get; set; }
    public int CourseCount { get; set; }
}

public class UserDetailsViewModel
{
    public IdentityUser User { get; set; } = null!;
    public UserProfile? Profile { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
}

public class ManageRolesViewModel
{
    public IdentityUser User { get; set; } = null!;
    public List<string> UserRoles { get; set; } = new();
    public List<RoleViewModel> AllRoles { get; set; } = new();
}

public class RoleViewModel
{
    public string RoleName { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}
