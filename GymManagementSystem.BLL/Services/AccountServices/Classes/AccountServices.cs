using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.AccountServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.DAL.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace GymManagementSystem.BLL.Services.AccountServices.Classes;

public class AccountServices : IAccountServices
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AccountServices> _logger;

    public AccountServices(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ILogger<AccountServices> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    public async Task<Result<ApplicationUser>> Login(LoginViewModel model)
    {
        if (model == null)
            return Result<ApplicationUser>.Fail("The Model Is Null", ResultKind.ValidationFailed);
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
            return Result<ApplicationUser>.Fail("Invalid email or password.", ResultKind.ValidationFailed);
        var checkPassword = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (checkPassword.Succeeded)
            return Result<ApplicationUser>.Ok(user);
        else if (checkPassword.IsLockedOut)
            return Result<ApplicationUser>.Fail("Your Account Is Locked Now", ResultKind.LockedAccount);
        else
            return Result<ApplicationUser>.Fail("Invalid email or password.", ResultKind.ValidationFailed);
    }

    public async Task<Result<ApplicationUser>> GetUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result<ApplicationUser>.NotFound("User Not Found");
        return Result<ApplicationUser>.Ok(user);
    }

    public async Task<IEnumerable<string>> GetRolesAsync(ApplicationUser user)
        => await _userManager.GetRolesAsync(user);

    public async Task<Result> UpdateProfileAsync(string userId, EditProfileViewModel model)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.NotFound("User Not Found");

        var email = model.Email.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var owner = await _userManager.FindByEmailAsync(email);
            if (owner is not null && owner.Id != user.Id)
                return Result.Validation("That email is already used by another account.");

            var setEmail = await _userManager.SetEmailAsync(user, email);
            if (!setEmail.Succeeded)
                return Result.Validation(string.Join(" ", setEmail.Errors.Select(e => e.Description)));
        }

        user.FristName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result.Fail(string.Join(" ", result.Errors.Select(e => e.Description)));

        return Result.Ok();
    }

    public async Task<Result> DeleteAccountAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.NotFound("User Not Found");

        if (await _userManager.IsInRoleAsync(user, "SuperAdmin"))
        {
            var superAdmins = await _userManager.GetUsersInRoleAsync("SuperAdmin");
            if (superAdmins.Count(u => !u.IsDeleted && u.Id != user.Id) == 0)
                return Result.Validation("This is the last SuperAdmin account, so it cannot be deleted.");
        }

        user.IsDeleted = true;
        user.DeletedAt = DateTime.Now;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;

        await _userManager.UpdateSecurityStampAsync(user);
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result.Fail(string.Join(" ", result.Errors.Select(e => e.Description)));

        return Result.Ok();
    }

    public async Task<Result> ChangePasswordAsync(string userId, ChangePasswordViewModel model)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.NotFound("User Not Found");

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
            return Result.Validation(string.Join(" ", result.Errors.Select(e => e.Description)));

        // Keep the current session valid after the password change.
        await _signInManager.RefreshSignInAsync(user);
        return Result.Ok();
    }

    public async Task LogoutAsync()
    {
        await _signInManager.SignOutAsync();
    }
}
