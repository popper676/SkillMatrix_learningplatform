using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Controllers;

public class ModulesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<IdentityUser> _userManager;

	public ModulesController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
	{
		_db = db;
		_userManager = userManager;
	}

	// Learning view for students
	[AllowAnonymous]
	public async Task<IActionResult> Learn(int id)
	{
		var module = await _db.Modules.Include(m => m.Course).FirstOrDefaultAsync(m => m.Id == id);
		if (module == null) return NotFound();
		
		// Check if user is enrolled (if authenticated)
		bool isEnrolled = false;
		if (User.Identity?.IsAuthenticated == true)
		{
			var userId = _userManager.GetUserId(User);
			isEnrolled = await _db.Enrollments
				.AnyAsync(e => e.UserId == userId && e.CourseId == module.CourseId);
		}

		ViewBag.IsEnrolled = isEnrolled;
		return View(module);
	}

	[HttpPost]
	[Authorize]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> ToggleComplete(int id)
	{
		var userId = _userManager.GetUserId(User);
		if (userId == null) return Unauthorized();
		
		// Check if user is enrolled in the course
		var module = await _db.Modules.FindAsync(id);
		if (module == null) return NotFound();
		
		var isEnrolled = await _db.Enrollments
			.AnyAsync(e => e.UserId == userId && e.CourseId == module.CourseId);
			
		if (!isEnrolled)
		{
			TempData["ToastMessage"] = "You must be enrolled to mark modules as complete!";
			TempData["ToastType"] = "error";
			return RedirectToAction(nameof(Learn), new { id });
		}
		
		var progress = await _db.UserModuleProgresses.FindAsync(userId, id);
		if (progress == null)
		{
			progress = new UserModuleProgress { UserId = userId, ModuleId = id, IsCompleted = true };
			_db.UserModuleProgresses.Add(progress);
		}
		else
		{
			progress.IsCompleted = !progress.IsCompleted;
			progress.UpdatedAtUtc = DateTime.UtcNow;
		}
		await _db.SaveChangesAsync();
		
		TempData["ToastMessage"] = progress.IsCompleted ? "Module marked as completed!" : "Module marked as incomplete!";
		TempData["ToastType"] = "success";
		return RedirectToAction(nameof(Learn), new { id });
	}

	// Module management for teachers/admins
	[Authorize(Roles = "Admin,Teacher")]
	public async Task<IActionResult> Index(int courseId)
	{
		var course = await _db.Courses
			.Include(c => c.Modules.OrderBy(m => m.OrderIndex))
			.FirstOrDefaultAsync(c => c.Id == courseId);
			
		if (course == null) return NotFound();
		
		// Teachers can only manage their own courses
		if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
		{
			var userId = _userManager.GetUserId(User);
			if (course.InstructorId != userId)
			{
				TempData["ToastMessage"] = "You can only manage your own courses!";
				TempData["ToastType"] = "error";
				return RedirectToAction("Index", "Courses");
			}
		}
		
		ViewBag.Course = course;
		return View(course.Modules);
	}

	[Authorize(Roles = "Admin,Teacher")]
	public async Task<IActionResult> Create(int courseId)
	{
		var course = await _db.Courses.FindAsync(courseId);
		if (course == null) return NotFound();
		
		// Teachers can only manage their own courses
		if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
		{
			var userId = _userManager.GetUserId(User);
			if (course.InstructorId != userId)
			{
				TempData["ToastMessage"] = "You can only manage your own courses!";
				TempData["ToastType"] = "error";
				return RedirectToAction("Index", "Courses");
			}
		}
		
		ViewBag.Course = course;
		return View(new Module { CourseId = courseId });
	}

	[HttpPost]
	[Authorize(Roles = "Admin,Teacher")]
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

	[Authorize(Roles = "Admin,Teacher")]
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
				return RedirectToAction("Index", "Courses");
			}
		}
		
		return View(module);
	}

	[HttpPost]
	[Authorize(Roles = "Admin,Teacher")]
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
				return RedirectToAction("Index", "Courses");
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

	[Authorize(Roles = "Admin,Teacher")]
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
				return RedirectToAction("Index", "Courses");
			}
		}
		
		return View(module);
	}

	[HttpPost, ActionName("Delete")]
	[Authorize(Roles = "Admin,Teacher")]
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
					return RedirectToAction("Index", "Courses");
				}
			}
			
			var courseId = module.CourseId;
			_db.Modules.Remove(module);
			await _db.SaveChangesAsync();
			
			TempData["ToastMessage"] = "Module deleted successfully!";
			TempData["ToastType"] = "success";
			return RedirectToAction(nameof(Index), new { courseId });
		}
		return RedirectToAction("Index", "Courses");
	}
}


