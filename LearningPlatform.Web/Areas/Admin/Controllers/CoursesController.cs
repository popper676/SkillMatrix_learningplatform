using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Teacher")]
public class CoursesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public CoursesController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private async Task<bool> CanManageCourse(int courseId)
    {
        // Admins can manage all courses
        if (User.IsInRole("Admin")) return true;

        // Teachers can only manage their own courses
        if (User.IsInRole("Teacher"))
        {
            var userId = _userManager.GetUserId(User);
            var course = await _db.Courses.FindAsync(courseId);
            return course?.InstructorId == userId;
        }

        return false;
    }

    // List courses for management
    public async Task<IActionResult> Index()
    {
        IQueryable<Course> coursesQuery = _db.Courses.Include(c => c.Instructor).Include(c => c.Modules);

        // Teachers see only their courses, Admins see all
        if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);
            coursesQuery = coursesQuery.Where(c => c.InstructorId == userId);
            ViewBag.IsTeacher = true;
        }
        else
        {
            ViewBag.IsTeacher = false;
        }

        var courses = await coursesQuery.OrderByDescending(c => c.CreatedAtUtc).ToListAsync();
        return View(courses);
    }

    // Create course
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] Course course)
    {
        if (!ModelState.IsValid) return View(course);
        
        // Set instructor info
        var userId = _userManager.GetUserId(User);
        var user = await _userManager.GetUserAsync(User);
        course.InstructorId = userId;
        course.InstructorName = user?.Email;
        
        _db.Courses.Add(course);
        await _db.SaveChangesAsync();
        
        TempData["ToastMessage"] = "Course created successfully!";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index));
    }

    // Edit course
    public async Task<IActionResult> Edit(int id)
    {
        if (!await CanManageCourse(id))
        {
            TempData["ToastMessage"] = "You can only edit your own courses!";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        var course = await _db.Courses.FindAsync(id);
        if (course == null) return NotFound();
        
        return View(course);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [FromForm] Course input)
    {
        if (id != input.Id) return BadRequest();
        
        if (!await CanManageCourse(id))
        {
            TempData["ToastMessage"] = "You can only edit your own courses!";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid) return View(input);
        
        var existingCourse = await _db.Courses.FindAsync(id);
        if (existingCourse == null) return NotFound();
        
        // Update properties
        existingCourse.Title = input.Title;
        existingCourse.Description = input.Description;
        existingCourse.ThumbnailUrl = input.ThumbnailUrl;
        existingCourse.Category = input.Category;
        existingCourse.EstimatedHours = input.EstimatedHours;
        existingCourse.Price = input.Price;
        existingCourse.IsFree = input.IsFree;
        
        await _db.SaveChangesAsync();
        
        TempData["ToastMessage"] = "Course updated successfully!";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index));
    }

    // Delete course
    public async Task<IActionResult> Delete(int id)
    {
        if (!await CanManageCourse(id))
        {
            TempData["ToastMessage"] = "You can only delete your own courses!";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        var course = await _db.Courses.Include(c => c.Modules).FirstOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound();
        
        return View(course);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!await CanManageCourse(id))
        {
            TempData["ToastMessage"] = "You can only delete your own courses!";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(Index));
        }

        var course = await _db.Courses.FindAsync(id);
        if (course != null)
        {
            _db.Courses.Remove(course);
            await _db.SaveChangesAsync();
            
            TempData["ToastMessage"] = "Course deleted successfully!";
            TempData["ToastType"] = "success";
        }
        return RedirectToAction(nameof(Index));
    }
}
