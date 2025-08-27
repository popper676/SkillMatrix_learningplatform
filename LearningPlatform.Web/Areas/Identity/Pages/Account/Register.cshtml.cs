using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;

namespace LearningPlatform.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
	private readonly UserManager<IdentityUser> _userManager;
	private readonly SignInManager<IdentityUser> _signInManager;
	private readonly ApplicationDbContext _db;

	public RegisterModel(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, ApplicationDbContext db)
	{
		_userManager = userManager;
		_signInManager = signInManager;
		_db = db;
	}

	[BindProperty]
	public InputModel Input { get; set; } = new();

	public string? ReturnUrl { get; set; }

	public class InputModel
	{
		[Required]
		[Display(Name = "Full Name")]
		[StringLength(100)]
		public string FullName { get; set; } = string.Empty;

		[Required]
		[Display(Name = "Username")]
		[StringLength(50)]
		[RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers, and underscores")]
		public string Username { get; set; } = string.Empty;

		[Required]
		[EmailAddress]
		public string Email { get; set; } = string.Empty;

		[Required]
		[StringLength(100, ErrorMessage = "{0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
		[DataType(DataType.Password)]
		public string Password { get; set; } = string.Empty;

		[DataType(DataType.Password)]
		[Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
		public string ConfirmPassword { get; set; } = string.Empty;
	}

	public void OnGet(string? returnUrl = null)
	{
		ReturnUrl = returnUrl;
	}

	public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
	{
		ReturnUrl ??= Url.Content("~/");
		if (!ModelState.IsValid)
		{
			return Page();
		}

		var user = new IdentityUser { UserName = Input.Username, Email = Input.Email, EmailConfirmed = true };
		var result = await _userManager.CreateAsync(user, Input.Password);
		if (result.Succeeded)
		{
			try
			{
				// Create user profile
				var userProfile = new UserProfile
				{
					UserId = user.Id,
					FullName = Input.FullName,
					Username = Input.Username,
					PhoneNumber = user.PhoneNumber
				};
				
				_db.UserProfiles.Add(userProfile);
				await _db.SaveChangesAsync();
				
				await _signInManager.SignInAsync(user, isPersistent: false);
				TempData["ToastMessage"] = $"Welcome to SkillMatrix, {Input.FullName}!";
				TempData["ToastType"] = "success";
				return LocalRedirect(ReturnUrl);
			}
			catch (Exception ex)
			{
				// If profile creation fails, still allow login but show warning
				await _signInManager.SignInAsync(user, isPersistent: false);
				TempData["ToastMessage"] = $"Account created but profile setup incomplete. Please update your profile.";
				TempData["ToastType"] = "error";
				return LocalRedirect(ReturnUrl);
			}
		}
		foreach (var error in result.Errors)
		{
			ModelState.AddModelError(string.Empty, error.Description);
		}
		TempData["ToastMessage"] = "Registration failed. Please check the form.";
		TempData["ToastType"] = "error";
		return Page();
	}
}


