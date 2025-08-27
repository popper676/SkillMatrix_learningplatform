using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using LearningPlatform.Web.Data;
using LearningPlatform.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Web.Areas.Identity.Pages.Account.Manage;

public class IndexModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public IndexModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public string Username { get; set; } = string.Empty;

    [TempData]
    public string? StatusMessage { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [Display(Name = "Full Name")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Bio")]
        [StringLength(500)]
        public string? Bio { get; set; }

        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Profile Picture URL")]
        public string? ProfilePictureUrl { get; set; }
    }

    private async Task LoadAsync(IdentityUser user)
    {
        var userName = await _userManager.GetUserNameAsync(user);
        var phoneNumber = await _userManager.GetPhoneNumberAsync(user);
        var userProfile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);

        Username = userName ?? "";

        Input = new InputModel
        {
            FullName = userProfile?.FullName ?? "",
            Bio = userProfile?.Bio,
            PhoneNumber = phoneNumber,
            ProfilePictureUrl = userProfile?.ProfilePictureUrl
        };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        await LoadAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(user);
            return Page();
        }

        var phoneNumber = await _userManager.GetPhoneNumberAsync(user);
        var userProfile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);

        // Update phone number if changed
        if (Input.PhoneNumber != phoneNumber)
        {
            var setPhoneResult = await _userManager.SetPhoneNumberAsync(user, Input.PhoneNumber);
            if (!setPhoneResult.Succeeded)
            {
                StatusMessage = "Unexpected error when trying to set phone number.";
                return RedirectToPage();
            }
        }

        // Update or create user profile
        if (userProfile == null)
        {
            userProfile = new UserProfile
            {
                UserId = user.Id,
                FullName = Input.FullName,
                Bio = Input.Bio,
                PhoneNumber = Input.PhoneNumber,
                ProfilePictureUrl = Input.ProfilePictureUrl
            };
            _db.UserProfiles.Add(userProfile);
        }
        else
        {
            userProfile.FullName = Input.FullName;
            userProfile.Bio = Input.Bio;
            userProfile.PhoneNumber = Input.PhoneNumber;
            userProfile.ProfilePictureUrl = Input.ProfilePictureUrl;
            userProfile.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        await _signInManager.RefreshSignInAsync(user);
        
        TempData["ToastMessage"] = "Your profile has been updated";
        TempData["ToastType"] = "success";
        StatusMessage = "Your profile has been updated";
        return RedirectToPage();
    }
}
