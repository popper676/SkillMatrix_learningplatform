using LearningPlatform.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public DashboardController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var stats = new
        {
            TotalCourses = await _db.Courses.CountAsync(),
            TotalModules = await _db.Modules.CountAsync(),
            TotalEnrollments = await _db.Enrollments.CountAsync(),
            TotalUsers = await _userManager.Users.CountAsync(),
            RecentCourses = await _db.Courses
                .Include(c => c.Instructor)
                .OrderByDescending(c => c.CreatedAtUtc)
                .Take(5)
                .ToListAsync(),
            RecentEnrollments = await _db.Enrollments
                .Include(e => e.Course)
                .Include(e => e.User)
                .OrderByDescending(e => e.EnrolledAtUtc)
                .Take(5)
                .ToListAsync()
        };

        return View(stats);
    }
}
