using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Teacher")]
public class ModulesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public ModulesController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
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

    // Module management for teachers/admins
    public async Task<IActionResult> Index(int courseId)
    {
        if (!await CanManageCourse(courseId))
        {
            TempData["ToastMessage"] = "You can only manage your own courses!";
            TempData["ToastType"] = "error";
            return RedirectToAction("Index", "Dashboard");
        }

        var course = await _db.Courses
            .Include(c => c.Modules.OrderBy(m => m.OrderIndex))
            .FirstOrDefaultAsync(c => c.Id == courseId);
            
        if (course == null) return NotFound();
        
        ViewBag.Course = course;
        return View(course.Modules);
    }

    public async Task<IActionResult> Create(int courseId)
    {
        if (!await CanManageCourse(courseId))
        {
            TempData["ToastMessage"] = "You can only manage your own courses!";
            TempData["ToastType"] = "error";
            return RedirectToAction("Index", "Dashboard");
        }

        var course = await _db.Courses.FindAsync(courseId);
        if (course == null) return NotFound();
        
        ViewBag.Course = course;
        return View(new Module { CourseId = courseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] Module module)
    {
        if (!ModelState.IsValid) 
        {
            var course = await _db.Courses.FindAsync(module.CourseId);
            ViewBag.Course = course;
            return View(module);
        }
        
        // Set order index
        var maxOrder = await _db.Modules
            .Where(m => m.CourseId == module.CourseId)
            .MaxAsync(m => (int?)m.OrderIndex) ?? 0;
        module.OrderIndex = maxOrder + 1;
        
        _db.Modules.Add(module);
        await _db.SaveChangesAsync();
        
        TempData["ToastMessage"] = "Module created successfully!";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index), new { courseId = module.CourseId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var module = await _db.Modules.Include(m => m.Course).FirstOrDefaultAsync(m => m.Id == id);
        if (module == null) return NotFound();
        
        // Teachers can only manage their own courses
        if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);
            if (module.Course?.InstructorId != userId)
            {
                TempData["ToastMessage"] = "You can only manage your own courses!";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index", "Dashboard");
            }
        }
        
        return View(module);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [FromForm] Module input)
    {
        if (id != input.Id) return BadRequest();
        if (!ModelState.IsValid) return View(input);
        
        var existingModule = await _db.Modules.Include(m => m.Course).FirstOrDefaultAsync(m => m.Id == id);
        if (existingModule == null) return NotFound();
        
        // Teachers can only manage their own courses
        if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);
            if (existingModule.Course?.InstructorId != userId)
            {
                TempData["ToastMessage"] = "You can only manage your own courses!";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index", "Dashboard");
            }
        }
        
        // Update properties
        existingModule.Title = input.Title;
        existingModule.Description = input.Description;
        existingModule.ContentHtml = input.ContentHtml;
        existingModule.VideoUrl = input.VideoUrl;
        existingModule.ImageUrl = input.ImageUrl;
        existingModule.DocumentUrl = input.DocumentUrl;
        existingModule.EstimatedMinutes = input.EstimatedMinutes;
        existingModule.OrderIndex = input.OrderIndex;
        
        await _db.SaveChangesAsync();
        
        TempData["ToastMessage"] = "Module updated successfully!";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index), new { courseId = existingModule.CourseId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var module = await _db.Modules.Include(m => m.Course).FirstOrDefaultAsync(m => m.Id == id);
        if (module == null) return NotFound();
        
        // Teachers can only manage their own courses
        if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);
            if (module.Course?.InstructorId != userId)
            {
                TempData["ToastMessage"] = "You can only manage your own courses!";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index", "Dashboard");
            }
        }
        
        return View(module);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var module = await _db.Modules.Include(m => m.Course).FirstOrDefaultAsync(m => m.Id == id);
        if (module != null)
        {
            // Teachers can only manage their own courses
            if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
            {
                var userId = _userManager.GetUserId(User);
                if (module.Course?.InstructorId != userId)
                {
                    TempData["ToastMessage"] = "You can only manage your own courses!";
                    TempData["ToastType"] = "error";
                    return RedirectToAction("Index", "Dashboard");
                }
            }
            
            var courseId = module.CourseId;
            _db.Modules.Remove(module);
            await _db.SaveChangesAsync();
            
            TempData["ToastMessage"] = "Module deleted successfully!";
            TempData["ToastType"] = "success";
            return RedirectToAction(nameof(Index), new { courseId });
        }
        return RedirectToAction("Index", "Dashboard");
    }
}
