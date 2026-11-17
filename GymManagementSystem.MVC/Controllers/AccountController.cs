using FluentValidation;
using GymManagementSystem.BLL.Services.AccountServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.MVC.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace GymManagementSystem.PL.Controllers;

public class AccountController : Controller
{
    private readonly IValidator<LoginViewModel> _loginValidator;
    private readonly IAccountServices _accountServices;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IAccountServices accountServices, ILogger<AccountController> logger, IValidator<LoginViewModel> loginValidator)
    {
        _accountServices = accountServices;
        _logger = logger;
        _loginValidator = loginValidator;
    }

    public IActionResult Login()
    {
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
    public IActionResult AccessDenied() => View();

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
