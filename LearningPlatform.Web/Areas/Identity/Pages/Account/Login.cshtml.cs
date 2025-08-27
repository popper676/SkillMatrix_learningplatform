using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LearningPlatform.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel : PageModel
{
	private readonly SignInManager<IdentityUser> _signInManager;
	private readonly UserManager<IdentityUser> _userManager;
	private readonly ILogger<LoginModel> _logger;

	public LoginModel(SignInManager<IdentityUser> signInManager, UserManager<IdentityUser> userManager, ILogger<LoginModel> logger)
	{
		_signInManager = signInManager;
		_userManager = userManager;
		_logger = logger;
	}

	[BindProperty]
	public InputModel Input { get; set; } = new();

	public string? ReturnUrl { get; set; }

	public class InputModel
	{
		[Required]
		[EmailAddress]
		public string Email { get; set; } = string.Empty;

		[Required]
		[DataType(DataType.Password)]
		public string Password { get; set; } = string.Empty;

		[Display(Name = "Remember me")]
		public bool RememberMe { get; set; }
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

		// Try to find user by email first, then use their username for login
		var user = await _userManager.FindByEmailAsync(Input.Email);
		string loginName = user?.UserName ?? Input.Email;
		
		var result = await _signInManager.PasswordSignInAsync(loginName, Input.Password, Input.RememberMe, lockoutOnFailure: true);
		if (result.Succeeded)
		{
			_logger.LogInformation("User logged in.");
			TempData["ToastMessage"] = "Logged in successfully";
			TempData["ToastType"] = "success";
			return LocalRedirect(ReturnUrl);
		}
		if (result.RequiresTwoFactor)
		{
			return RedirectToPage("./LoginWith2fa", new { ReturnUrl = ReturnUrl, RememberMe = Input.RememberMe });
		}
		if (result.IsLockedOut)
		{
			ModelState.AddModelError(string.Empty, "Account locked. Try again later.");
			TempData["ToastMessage"] = "Account locked. Try again later.";
			TempData["ToastType"] = "error";
			return Page();
		}

		ModelState.AddModelError(string.Empty, "Invalid login attempt.");
		TempData["ToastMessage"] = "Invalid email or password.";
		TempData["ToastType"] = "error";
		return Page();
	}
}


