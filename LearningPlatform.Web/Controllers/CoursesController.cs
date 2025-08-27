using System.Diagnostics.CodeAnalysis;
using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Controllers;

public class CoursesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<IdentityUser> _userManager;

	public CoursesController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
	{
		_db = db;
		_userManager = userManager;
	}

	// GET: /Courses
	[AllowAnonymous]
	public async Task<IActionResult> Index()
	{
		var courses = await _db.Courses.AsNoTracking().ToListAsync();
		return View(courses);
	}

	// GET: /Courses/Details/5
	[AllowAnonymous]
	public async Task<IActionResult> Details(int id)
	{
		var course = await _db.Courses
			.Include(c => c.Modules.OrderBy(m => m.OrderIndex))
			.Include(c => c.Instructor)
			.AsNoTracking()
			.FirstOrDefaultAsync(c => c.Id == id);
			
		if (course == null) return NotFound();

		// Check if user is enrolled (if authenticated)
		bool isEnrolled = false;
		if (User.Identity?.IsAuthenticated == true)
		{
			var userId = _userManager.GetUserId(User);
			isEnrolled = await _db.Enrollments
				.AnyAsync(e => e.UserId == userId && e.CourseId == id);
		}

		ViewBag.IsEnrolled = isEnrolled;
		return View(course);
	}

	// Admin and Teacher CRUD
	[Authorize(Roles = "Admin,Teacher")]
	public IActionResult Create() => View();

	[HttpPost]
	[Authorize(Roles = "Admin,Teacher")]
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

	[Authorize(Roles = "Admin,Teacher")]
	public async Task<IActionResult> Edit(int id)
	{
		var course = await _db.Courses.FindAsync(id);
		if (course == null) return NotFound();
		
		// Teachers can only edit their own courses
		if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
		{
			var userId = _userManager.GetUserId(User);
			if (course.InstructorId != userId)
			{
				TempData["ToastMessage"] = "You can only edit your own courses!";
				TempData["ToastType"] = "error";
				return RedirectToAction(nameof(Index));
			}
		}
		
		return View(course);
	}

	[HttpPost]
	[Authorize(Roles = "Admin,Teacher")]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, [FromForm] Course input)
	{
		if (id != input.Id) return BadRequest();
		if (!ModelState.IsValid) return View(input);
		
		var existingCourse = await _db.Courses.FindAsync(id);
		if (existingCourse == null) return NotFound();
		
		// Teachers can only edit their own courses
		if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
		{
			var userId = _userManager.GetUserId(User);
			if (existingCourse.InstructorId != userId)
			{
				TempData["ToastMessage"] = "You can only edit your own courses!";
				TempData["ToastType"] = "error";
				return RedirectToAction(nameof(Index));
			}
		}
		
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

	[Authorize(Roles = "Admin,Teacher")]
	public async Task<IActionResult> Delete(int id)
	{
		var course = await _db.Courses.FindAsync(id);
		if (course == null) return NotFound();
		
		// Teachers can only delete their own courses
		if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
		{
			var userId = _userManager.GetUserId(User);
			if (course.InstructorId != userId)
			{
				TempData["ToastMessage"] = "You can only delete your own courses!";
				TempData["ToastType"] = "error";
				return RedirectToAction(nameof(Index));
			}
		}
		
		return View(course);
	}

	[HttpPost, ActionName("Delete")]
	[Authorize(Roles = "Admin,Teacher")]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> DeleteConfirmed(int id)
	{
		var course = await _db.Courses.FindAsync(id);
		if (course != null)
		{
			// Teachers can only delete their own courses
			if (User.IsInRole("Teacher") && !User.IsInRole("Admin"))
			{
				var userId = _userManager.GetUserId(User);
				if (course.InstructorId != userId)
				{
					TempData["ToastMessage"] = "You can only delete your own courses!";
					TempData["ToastType"] = "error";
					return RedirectToAction(nameof(Index));
				}
			}
			
			_db.Courses.Remove(course);
			await _db.SaveChangesAsync();
			
			TempData["ToastMessage"] = "Course deleted successfully!";
			TempData["ToastType"] = "success";
		}
		return RedirectToAction(nameof(Index));
	}
}


