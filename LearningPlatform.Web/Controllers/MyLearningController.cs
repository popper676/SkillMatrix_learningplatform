using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Controllers;

[Authorize]
public class MyLearningController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public MyLearningController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Unauthorized();

        var enrollments = await _db.Enrollments
            .Include(e => e.Course)
            .ThenInclude(c => c!.Modules)
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.EnrolledAtUtc)
            .ToListAsync();

        // Update progress for each enrollment
        foreach (var enrollment in enrollments)
        {
            if (enrollment.Course != null)
            {
                var completedCount = await _db.UserModuleProgresses
                    .Where(p => p.UserId == userId && 
                               p.Module!.CourseId == enrollment.CourseId && 
                               p.IsCompleted)
                    .CountAsync();

                enrollment.CompletedModules = completedCount;
                enrollment.TotalModules = enrollment.Course.Modules.Count;
                enrollment.IsCompleted = enrollment.TotalModules > 0 && 
                                        enrollment.CompletedModules >= enrollment.TotalModules;

                if (enrollment.IsCompleted && enrollment.CompletedAtUtc == null)
                {
                    enrollment.CompletedAtUtc = DateTime.UtcNow;
                    _db.Enrollments.Update(enrollment);
                }
            }
        }

        await _db.SaveChangesAsync();
        return View(enrollments);
    }

    public async Task<IActionResult> Certificate(int courseId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Unauthorized();

        // Check if user completed the course
        var enrollment = await _db.Enrollments
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId && e.IsCompleted);

        if (enrollment?.Course == null)
        {
            TempData["ToastMessage"] = "You must complete the course to get a certificate!";
            TempData["ToastType"] = "error";
            return RedirectToAction("Index");
        }

        // Check if certificate already exists
        var existingCert = await _db.Certificates
            .FirstOrDefaultAsync(c => c.UserId == userId && c.CourseId == courseId);

        		if (existingCert == null)
		{
			// Create certificate
			var user = await _userManager.GetUserAsync(User);
			var userProfile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
			var certificateNumber = $"CERT-{DateTime.UtcNow:yyyyMMdd}-{courseId:D4}-{userId.Substring(0, 8).ToUpper()}";

			existingCert = new Certificate
			{
				UserId = userId,
				CourseId = courseId,
				CertificateNumber = certificateNumber,
				StudentName = userProfile?.FullName ?? user?.Email ?? "Student",
				CourseName = enrollment.Course.Title,
				IssuedAtUtc = DateTime.UtcNow
			};

			_db.Certificates.Add(existingCert);
			await _db.SaveChangesAsync();
		}

        return View(existingCert);
    }

    [HttpGet]
    public async Task<IActionResult> PrintCertificate(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Unauthorized();

        var certificate = await _db.Certificates
            .Include(c => c.Course)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (certificate == null) return NotFound();

        return View("PrintCertificate", certificate);
    }
}
