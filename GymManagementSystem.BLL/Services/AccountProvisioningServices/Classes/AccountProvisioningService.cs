using System.Security.Cryptography;
using System.Text;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymManagementSystem.BLL.Services.AccountProvisioningServices.Classes;

/// <summary>
/// Creates the ASP.NET Identity account for a member or a trainer and links it to the record,
/// so the person can sign in with the email stored on that record.
/// </summary>
public class AccountProvisioningService : IAccountProvisioningService
{
    public const string MemberRole = "Member";
    public const string TrainerRole = "Trainer";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRecycleBinRepository _allRows;

    public AccountProvisioningService(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork,
        IRecycleBinRepository allRows)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _allRows = allRows;
    }

    public async Task<Result<ProvisionedLoginViewModel>> EnsureMemberAccountAsync(int memberId)
    {
        var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(memberId);
        if (member is null)
            return Result<ProvisionedLoginViewModel>.NotFound("Member not found.");

        var result = await EnsureAccountAsync(member.ApplicationUserId, memberId, 0,
            member.Email, member.Name, member.Phone, MemberRole);
        if (!result.Success || result.Value is null)
            return result;

        if (!string.Equals(member.ApplicationUserId, result.Value.UserId, StringComparison.Ordinal))
        {
            member.ApplicationUserId = result.Value.UserId;
            await _unitOfWork.SaveChangesAsync();
        }

        return result;
    }

    public async Task<Result<ProvisionedLoginViewModel>> EnsureTrainerAccountAsync(int trainerId)
    {
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(trainerId);
        if (trainer is null)
            return Result<ProvisionedLoginViewModel>.NotFound("Trainer not found.");

        var result = await EnsureAccountAsync(trainer.ApplicationUserId, 0, trainerId,
            trainer.Email, trainer.Name, trainer.Phone, TrainerRole);
        if (!result.Success || result.Value is null)
            return result;

        if (!string.Equals(trainer.ApplicationUserId, result.Value.UserId, StringComparison.Ordinal))
        {
            trainer.ApplicationUserId = result.Value.UserId;
            await _unitOfWork.SaveChangesAsync();
        }

        return result;
    }

    public async Task<Result> DeactivateLinkedAccountAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return Result.Ok();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Ok();

        user.IsDeleted = true;
        user.DeletedAt = DateTime.Now;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;

        await _userManager.UpdateSecurityStampAsync(user);
        var updated = await _userManager.UpdateAsync(user);
        if (!updated.Succeeded)
            return Result.Fail(string.Join(" ", updated.Errors.Select(e => e.Description)));

        return Result.Ok();
    }

    public async Task<Result> SyncMemberAccountAsync(int memberId)
    {
        var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(memberId);
        if (member is null)
            return Result.NotFound("Member not found.");

        return await SyncAccountAsync(member.ApplicationUserId, member.Email, member.Name, member.Phone);
    }

    public async Task<Result> SyncTrainerAccountAsync(int trainerId)
    {
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(trainerId);
        if (trainer is null)
            return Result.NotFound("Trainer not found.");

        return await SyncAccountAsync(trainer.ApplicationUserId, trainer.Email, trainer.Name, trainer.Phone);
    }

    public async Task<Result> SyncRecordEmailFromAccountAsync(string userId, string email)
    {
        var address = (email ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(userId) || address.Length == 0)
            return Result.Ok();

        var member = await _allRows.All<Member>().FirstOrDefaultAsync(m => m.ApplicationUserId == userId);
        if (member is not null)
        {
            if (string.Equals(member.Email, address, StringComparison.OrdinalIgnoreCase))
                return Result.Ok();
            member.Email = address;
            try
            {
                await _unitOfWork.SaveChangesAsync();
            }
            catch
            {
                return Result.Validation(
                    "Your sign-in email changed, but the member record still shows the old email because another record already uses this one.");
            }
            return Result.Ok();
        }

        var trainer = await _allRows.All<Trainer>().FirstOrDefaultAsync(t => t.ApplicationUserId == userId);
        if (trainer is not null)
        {
            if (string.Equals(trainer.Email, address, StringComparison.OrdinalIgnoreCase))
                return Result.Ok();
            trainer.Email = address;
            try
            {
                await _unitOfWork.SaveChangesAsync();
            }
            catch
            {
                return Result.Validation(
                    "Your sign-in email changed, but the trainer record still shows the old email because another record already uses this one.");
            }
        }

        return Result.Ok();
    }

    private async Task<Result> SyncAccountAsync(string? userId, string? email, string fullName, string? phone)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return Result.Ok();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Ok();

        var address = (email ?? string.Empty).Trim();
        if (address.Length == 0)
            return Result.Validation("The record has no email, so the login keeps its old email.");

        if (!string.Equals(user.Email, address, StringComparison.OrdinalIgnoreCase))
        {
            var owner = await _userManager.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Email == address);
            if (owner is not null && owner.Id != user.Id)
                return Result.Validation($"The email {address} already belongs to another account, so the login still uses {user.Email}.");

            var setEmail = await _userManager.SetEmailAsync(user, address);
            if (!setEmail.Succeeded)
                return Result.Validation(string.Join(" ", setEmail.Errors.Select(e => e.Description)));

            var setUserName = await _userManager.SetUserNameAsync(user, address);
            if (!setUserName.Succeeded)
                return Result.Validation(string.Join(" ", setUserName.Errors.Select(e => e.Description)));
        }

        var (firstName, lastName) = SplitName(fullName);
        user.FristName = firstName;
        user.LastName = lastName;
        user.PhoneNumber = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

        var updated = await _userManager.UpdateAsync(user);
        return updated.Succeeded
            ? Result.Ok()
            : Result.Fail(string.Join(" ", updated.Errors.Select(e => e.Description)));
    }

    private async Task<Result<ProvisionedLoginViewModel>> EnsureAccountAsync(
        string? currentUserId, int memberId, int trainerId, string? email, string fullName, string? phone, string role)
    {
        if (!string.IsNullOrWhiteSpace(currentUserId))
        {
            var linked = await _userManager.FindByIdAsync(currentUserId);
            if (linked is not null && !linked.IsDeleted)
                return Result<ProvisionedLoginViewModel>.Fail($"This person already has a login ({linked.Email}).");
        }

        var address = (email ?? string.Empty).Trim();
        if (address.Length == 0)
            return Result<ProvisionedLoginViewModel>.Fail("Add an email address to this record first: the login uses that email.");

        var existingUser = await _userManager.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == address);

        if (existingUser is not null)
        {
            if (await IsLinkedToAnotherPersonAsync(existingUser.Id, memberId, trainerId))
                return Result<ProvisionedLoginViewModel>.Fail(
                    $"The email {address} is already linked to another member or trainer record, so it cannot be used for this one.");

            // An active account keeps its own password: linking it to a record must not
            // change how the person signs in. Only a disabled account gets a fresh password.
            string? password = null;
            if (existingUser.IsDeleted)
            {
                password = await ReactivateAndResetAsync(existingUser);
                if (password is null)
                    return Result<ProvisionedLoginViewModel>.Fail("The existing account could not be prepared for sign in.");
            }

            await EnsureRoleAsync(existingUser, role);

            return Result<ProvisionedLoginViewModel>.Ok(new ProvisionedLoginViewModel
            {
                UserId = existingUser.Id,
                Email = address,
                Password = password,
                LinkedExistingAccount = true,
                Role = role
            });
        }

        var newPassword = GeneratePassword();
        var (firstName, lastName) = SplitName(fullName);

        var user = new ApplicationUser
        {
            UserName = address,
            Email = address,
            EmailConfirmed = true,
            FristName = firstName,
            LastName = lastName,
            PhoneNumber = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim()
        };

        var created = await _userManager.CreateAsync(user, newPassword);
        if (!created.Succeeded)
            return Result<ProvisionedLoginViewModel>.Fail(string.Join(" ", created.Errors.Select(e => e.Description)));

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
            return Result<ProvisionedLoginViewModel>.Fail(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

        return Result<ProvisionedLoginViewModel>.Ok(new ProvisionedLoginViewModel
        {
            UserId = user.Id,
            Email = address,
            Password = newPassword,
            LinkedExistingAccount = false,
            Role = role
        });
    }

    /// <summary>
    /// Checks every member and trainer row, including soft-deleted ones: the link column is unique,
    /// so a record in the recycle bin still owns the account it was linked to.
    /// </summary>
    private async Task<bool> IsLinkedToAnotherPersonAsync(string userId, int memberId, int trainerId)
    {
        var memberUsesIt = await _allRows.All<Member>()
            .AnyAsync(m => m.ApplicationUserId == userId && m.Id != memberId);
        if (memberUsesIt)
            return true;

        return await _allRows.All<Trainer>()
            .AnyAsync(t => t.ApplicationUserId == userId && t.Id != trainerId);
    }

    private async Task<string?> ReactivateAndResetAsync(ApplicationUser user)
    {
        user.IsDeleted = false;
        user.DeletedAt = null;
        user.LockoutEnd = null;

        var password = GeneratePassword();
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await _userManager.ResetPasswordAsync(user, token, password);
        if (!reset.Succeeded)
            return null;

        await _userManager.UpdateSecurityStampAsync(user);
        var updated = await _userManager.UpdateAsync(user);
        return updated.Succeeded ? password : null;
    }

    private async Task EnsureRoleAsync(ApplicationUser user, string role)
    {
        if (!await _userManager.IsInRoleAsync(user, role))
            await _userManager.AddToRoleAsync(user, role);
    }

    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var parts = (fullName ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return ("Member", "Account");
        if (parts.Length == 1)
            return (parts[0], "-");

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }

    /// <summary>
    /// Random password that satisfies the default Identity policy: upper, lower, digit and symbol.
    /// </summary>
    private static string GeneratePassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%*?";

        var all = upper + lower + digits + symbols;
        var chars = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
        };

        for (var i = 0; i < 8; i++)
            chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);

        var builder = new StringBuilder(chars.Count);
        foreach (var c in chars.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)))
            builder.Append(c);

        return builder.ToString();
    }
}
