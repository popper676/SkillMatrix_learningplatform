using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class EnrollmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<EnrollmentsController> _logger;

    public EnrollmentsController(ApplicationDbContext db, ILogger<EnrollmentsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // GET: Admin/Enrollments
    public async Task<IActionResult> Index(string searchTerm, string statusFilter, int page = 1)
    {
        var pageSize = 20;
        var query = _db.Enrollments
            .Include(e => e.User)
            .Include(e => e.Course)
            .AsQueryable();

        // Apply search filter
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(e => 
                e.User!.Email!.Contains(searchTerm) || 
                e.Course!.Title.Contains(searchTerm));
        }

        // Apply status filter
        if (!string.IsNullOrEmpty(statusFilter))
        {
            switch (statusFilter.ToLower())
            {
                case "completed":
                    query = query.Where(e => e.IsCompleted);
                    break;
                case "in-progress":
                    query = query.Where(e => !e.IsCompleted);
                    break;
            }
        }

        // Get total count for pagination
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        // Apply pagination
        var enrollments = await query
            .OrderByDescending(e => e.EnrolledAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.SearchTerm = searchTerm;
        ViewBag.StatusFilter = statusFilter;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;

        return View(enrollments);
    }

    // GET: Admin/Enrollments/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var enrollment = await _db.Enrollments
            .Include(e => e.User)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (enrollment == null)
        {
            return NotFound();
        }

        return View(enrollment);
    }

    // GET: Admin/Enrollments/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var enrollment = await _db.Enrollments
            .Include(e => e.User)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (enrollment == null)
        {
            return NotFound();
        }

        return View(enrollment);
    }

    // POST: Admin/Enrollments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,UserId,CourseId,EnrolledAtUtc,CompletedAtUtc,IsCompleted,CompletedModules,TotalModules")] Enrollment enrollment)
    {
        if (id != enrollment.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                var existingEnrollment = await _db.Enrollments.FindAsync(id);
                if (existingEnrollment == null)
                {
                    return NotFound();
                }

                // Update enrollment properties
                existingEnrollment.IsCompleted = enrollment.IsCompleted;
                existingEnrollment.CompletedModules = enrollment.CompletedModules;
                existingEnrollment.TotalModules = enrollment.TotalModules;

                // Set completion date if marking as completed
                if (enrollment.IsCompleted && !existingEnrollment.IsCompleted)
                {
                    existingEnrollment.CompletedAtUtc = DateTime.UtcNow;
                }
                else if (!enrollment.IsCompleted && existingEnrollment.IsCompleted)
                {
                    existingEnrollment.CompletedAtUtc = null;
                }

                await _db.SaveChangesAsync();
                TempData["ToastMessage"] = "Enrollment updated successfully!";
                TempData["ToastType"] = "success";
                
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EnrollmentExists(enrollment.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
        }

        // Reload related data for the view
        enrollment.User = await _db.Users.FindAsync(enrollment.UserId);
        enrollment.Course = await _db.Courses.FindAsync(enrollment.CourseId);
        
        return View(enrollment);
    }

    // POST: Admin/Enrollments/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var enrollment = await _db.Enrollments.FindAsync(id);
        if (enrollment == null)
        {
            return NotFound();
        }

        try
        {
            _db.Enrollments.Remove(enrollment);
            await _db.SaveChangesAsync();
            
            TempData["ToastMessage"] = "Enrollment deleted successfully!";
            TempData["ToastType"] = "success";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting enrollment {EnrollmentId}", id);
            TempData["ToastMessage"] = "Error deleting enrollment. Please try again.";
            TempData["ToastType"] = "error";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Admin/Enrollments/BulkDelete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkDelete(int[] enrollmentIds)
    {
        if (enrollmentIds == null || enrollmentIds.Length == 0)
        {
            TempData["ToastMessage"] = "No enrollments selected for deletion.";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var enrollmentsToDelete = await _db.Enrollments
                .Where(e => enrollmentIds.Contains(e.Id))
                .ToListAsync();

            _db.Enrollments.RemoveRange(enrollmentsToDelete);
            await _db.SaveChangesAsync();

            TempData["ToastMessage"] = $"{enrollmentsToDelete.Count} enrollment(s) deleted successfully!";
            TempData["ToastType"] = "success";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk deleting enrollments");
            TempData["ToastMessage"] = "Error deleting enrollments. Please try again.";
            TempData["ToastType"] = "error";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool EnrollmentExists(int id)
    {
        return _db.Enrollments.Any(e => e.Id == id);
    }
}
