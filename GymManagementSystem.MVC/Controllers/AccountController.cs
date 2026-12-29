using FluentValidation;
using GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;
using GymManagementSystem.BLL.Services.AccountServices.Interfaces;
using GymManagementSystem.BLL.Services.AttachmentServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.MVC.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Claims;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;

namespace GymManagementSystem.PL.Controllers;

public class AccountController : Controller
{
    private readonly IValidator<LoginViewModel> _loginValidator;
    private readonly IAccountServices _accountServices;
    private readonly IAccountProvisioningService _accountProvisioningService;
    private readonly ILogger<AccountController> _logger;
    private readonly IMemberServices _memberServices;
    private readonly IAttachmentServices _attachmentServices;

    public AccountController(IAccountServices accountServices, IAccountProvisioningService accountProvisioningService, ILogger<AccountController> logger, IValidator<LoginViewModel> loginValidator, IMemberServices memberServices, IAttachmentServices attachmentServices)
    {
        _accountServices = accountServices;
        _accountProvisioningService = accountProvisioningService;
        _logger = logger;
        _loginValidator = loginValidator;
        _memberServices = memberServices;
        _attachmentServices = attachmentServices;
    }

    public IActionResult Login()
    {
        // The site root is the login page, so a signed-in user who opens the bare address
        // would otherwise be asked to sign in again. Send them to the dashboard instead.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var validationResult = await _loginValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return View(model);
        }
        var result = await _accountServices.Login(model);

        if (!result.Success)
        {
            ModelState.AddModelError("InvalidLogin", result.error!.ToString());
            return View(model);
        }
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangeLanguage(string culture, string? returnUrl)
    {
        var cultureName = culture switch
        {
            "en-US" => "en-US",
            "ar-EG" => "ar-EG",
            _ => null
        };

        if (cultureName is null)
        {
            return BadRequest();
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(cultureName)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(10),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps
            });

        var safeReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Login))!;
        return LocalRedirect(RemoveCultureQueryParameters(safeReturnUrl));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        _logger.LogInformation("The User {UserName} Log Out", User.Identity!.Name);
        await _accountServices.LogoutAsync();
        return RedirectToAction(nameof(Login));
    }
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var result = await _accountServices.GetUserAsync(userId);
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Login));
        }

        var roles = await _accountServices.GetRolesAsync(result.Value);
        var memberId = await _memberServices.GetMemberIdForUserAsync(userId);
        var hasPhoto = memberId is not null
            ? await _memberServices.HasPhotoAsync(memberId.Value)
            : !string.IsNullOrWhiteSpace(result.Value.Photo);

        return View(new ProfileViewModel
        {
            FullName = $"{result.Value.FristName} {result.Value.LastName}".Trim(),
            UserName = result.Value.UserName ?? string.Empty,
            Email = result.Value.Email ?? string.Empty,
            PhoneNumber = result.Value.PhoneNumber,
            Roles = roles.ToList(),
            MemberId = memberId,
            HasPhoto = hasPhoto
        });
    }

    [Authorize]
    public async Task<IActionResult> EditProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var result = await _accountServices.GetUserAsync(userId);
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Profile));
        }

        return View(new EditProfileViewModel
        {
            FirstName = result.Value.FristName,
            LastName = result.Value.LastName,
            Email = result.Value.Email ?? string.Empty,
            PhoneNumber = result.Value.PhoneNumber
        });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> EditProfile(EditProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var result = await _accountServices.UpdateProfileAsync(userId, model);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return View(model);
        }

        var sync = await _accountProvisioningService.SyncRecordEmailFromAccountAsync(userId, model.Email);
        TempData["SuccessMessage"] = "Your profile was updated.";
        if (!sync.Success)
            TempData["ErrorMessage"] = sync.error;
        return RedirectToAction(nameof(Profile));
    }

    /// <summary>
    /// The picture of the signed-in person: the member record first, then the account record,
    /// then the neutral default icon. Works for every role.
    /// </summary>
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Avatar()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var memberId = await _memberServices.GetMemberIdForUserAsync(userId);
            if (memberId is not null)
            {
                var details = await _memberServices.GetMemberDetailsAsync(memberId.Value);
                if (details.Success && details.Value is not null && !string.IsNullOrWhiteSpace(details.Value.Photo))
                {
                    var memberFile = _attachmentServices.GetAsync(details.Value.Photo, "MemberPhotos");
                    if (memberFile is not null)
                        return File(memberFile.Value.stream, memberFile.Value.contentType);
                }
            }

            var user = await _accountServices.GetUserAsync(userId);
            if (user.Success && user.Value is not null)
            {
                var file = _accountServices.GetPhotoFile(user.Value);
                if (file is not null)
                    return File(file.Value.stream, file.Value.contentType);
            }
        }

        return DefaultAvatar();
    }

    private IActionResult DefaultAvatar()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "default-avatar.svg");
        if (!System.IO.File.Exists(path))
            return NotFound();
        return File(System.IO.File.ReadAllBytes(path), "image/svg+xml");
    }

    /// <summary>
    /// Uploads or removes the picture of the signed-in person, for every role.
    /// </summary>
    [Authorize]
    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 25 * 1024 * 1024)]
    public async Task<IActionResult> UpdatePhoto(IFormFile? photo, bool removePhoto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var memberId = await _memberServices.GetMemberIdForUserAsync(userId);
        var result = memberId is not null
            ? await _memberServices.UpdateMemberPhotoAsync(memberId.Value, photo, removePhoto)
            : await _accountServices.UpdatePhotoAsync(userId, photo, removePhoto);

        if (result.Success)
            TempData["SuccessMessage"] = "Your profile picture was updated.";
        else
            TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var result = await _accountServices.ChangePasswordAsync(userId, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.error ?? "The password could not be changed.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Your password was changed.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    public async Task<IActionResult> DeleteAccount()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var result = await _accountServices.GetUserAsync(userId);
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Profile));
        }

        return View(new ProfileViewModel
        {
            FullName = $"{result.Value.FristName} {result.Value.LastName}".Trim(),
            UserName = result.Value.UserName ?? string.Empty,
            Email = result.Value.Email ?? string.Empty,
            PhoneNumber = result.Value.PhoneNumber,
            Roles = (await _accountServices.GetRolesAsync(result.Value)).ToList()
        });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> DeleteAccountConfirmed()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction(nameof(Login));

        var result = await _accountServices.DeleteAccountAsync(userId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(DeleteAccount));
        }

        await _accountServices.LogoutAsync();
        TempData["SuccessMessage"] = "Your account was deleted.";
        return RedirectToAction(nameof(Login));
    }

    private static string RemoveCultureQueryParameters(string returnUrl)
    {
        var queryStart = returnUrl.IndexOf('?');
        if (queryStart < 0)
        {
            return returnUrl;
        }

        var path = returnUrl[..queryStart];
        var query = QueryHelpers.ParseQuery(returnUrl[(queryStart + 1)..]);
        var preservedValues = new List<KeyValuePair<string, string?>>();

        foreach (var parameter in query)
        {
            if (parameter.Key.Equals("culture", StringComparison.OrdinalIgnoreCase) ||
                parameter.Key.Equals("ui-culture", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            preservedValues.AddRange(parameter.Value.Select(value =>
                new KeyValuePair<string, string?>(parameter.Key, value)));
        }

        return path + QueryString.Create(preservedValues);
    }
}
