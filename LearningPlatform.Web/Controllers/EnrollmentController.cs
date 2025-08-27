using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Controllers;

[Authorize]
public class EnrollmentController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public EnrollmentController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int courseId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Unauthorized();

        // Check if already enrolled
        var existingEnrollment = await _db.Enrollments
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        if (existingEnrollment != null)
        {
            TempData["ToastMessage"] = "You are already enrolled in this course!";
            TempData["ToastType"] = "error";
            return RedirectToAction("Details", "Courses", new { id = courseId });
        }

        // Get course and module count
        var course = await _db.Courses
            .Include(c => c.Modules)
            .FirstOrDefaultAsync(c => c.Id == courseId);

        if (course == null)
        {
            TempData["ToastMessage"] = "Course not found!";
            TempData["ToastType"] = "error";
            return RedirectToAction("Index", "Courses");
        }

        // Create enrollment
        var enrollment = new Enrollment
        {
            UserId = userId,
            CourseId = courseId,
            TotalModules = course.Modules.Count,
            CompletedModules = 0,
            IsCompleted = false
        };

        _db.Enrollments.Add(enrollment);
        await _db.SaveChangesAsync();

        TempData["ToastMessage"] = $"Successfully enrolled in {course.Title}!";
        TempData["ToastType"] = "success";
        return RedirectToAction("Details", "Courses", new { id = courseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unenroll(int courseId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Unauthorized();

        var enrollment = await _db.Enrollments
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        if (enrollment != null)
        {
            _db.Enrollments.Remove(enrollment);
            await _db.SaveChangesAsync();

            TempData["ToastMessage"] = "Successfully unenrolled from course!";
            TempData["ToastType"] = "success";
        }

        return RedirectToAction("Details", "Courses", new { id = courseId });
    }
}
