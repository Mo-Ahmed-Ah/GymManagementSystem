using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.RecycleBinServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.RecycleBinViewModels;
using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GymManagementSystem.BLL.Services.RecycleBinServices.Classes;

/// <summary>
/// Staff-only recycle bin: lists soft-deleted rows and brings them back, with the
/// rules that keep the restored data consistent with the rest of the application.
/// </summary>
public class RecycleBinService : IRecycleBinService
{
    public const string MemberType = "Member";
    public const string TrainerType = "Trainer";
    public const string SessionType = "Session";
    public const string PlanType = "Plan";
    public const string MembershipType = "Membership";
    public const string BookingType = "Booking";
    public const string UserType = "User";

    private readonly IRecycleBinRepository _recycleBin;

    public RecycleBinService(IRecycleBinRepository recycleBin)
    {
        _recycleBin = recycleBin;
    }

    public async Task<RecycleBinViewModel> GetDeletedRecordsAsync(string? search = null)
    {
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToLowerInvariant();

        var members = await _recycleBin.All<Member>()
            .Where(m => m.IsDeleted && (term == null || (m.Name.ToLower().Contains(term) || m.Email.ToLower().Contains(term))))
            .OrderByDescending(m => m.DeletedAt)
            .Take(50)
            .Select(m => new DeletedRecordViewModel
            {
                Id = m.Id.ToString(),
                Title = m.Name,
                Subtitle = m.Email,
                DeletedAt = m.DeletedAt
            })
            .ToListAsync();

        var trainers = await _recycleBin.All<Trainer>()
            .Where(t => t.IsDeleted && (term == null || (t.Name.ToLower().Contains(term) || t.Email.ToLower().Contains(term))))
            .OrderByDescending(t => t.DeletedAt)
            .Take(50)
            .Select(t => new DeletedRecordViewModel
            {
                Id = t.Id.ToString(),
                Title = t.Name,
                Subtitle = t.Email,
                DeletedAt = t.DeletedAt
            })
            .ToListAsync();

        var sessions = await _recycleBin.All<Session>()
            .Where(s => s.IsDeleted && (term == null || s.Description.ToLower().Contains(term)))
            .OrderByDescending(s => s.DeletedAt)
            .Take(50)
            .Select(s => new DeletedRecordViewModel
            {
                Id = s.Id.ToString(),
                Title = s.Description,
                Subtitle = s.Category.CategoryName + " - " + s.Trainer.Name,
                DeletedAt = s.DeletedAt
            })
            .ToListAsync();

        var plans = await _recycleBin.All<Plan>()
            .Where(p => p.IsDeleted && (term == null || (p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term))))
            .OrderByDescending(p => p.DeletedAt)
            .Take(50)
            .Select(p => new DeletedRecordViewModel
            {
                Id = p.Id.ToString(),
                Title = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" && !string.IsNullOrWhiteSpace(p.NameAr) ? p.NameAr! : p.Name,
                Subtitle = BidiFormat.Ltr($"{p.Price:0.##} EGP / {p.DurationDays} days"),
                DeletedAt = p.DeletedAt
            })
            .ToListAsync();

        var memberships = await _recycleBin.All<MemberShip>()
            .Where(m => m.IsDeleted && (term == null || m.Member.Name.Contains(term) || m.Plan.Name.Contains(term)))
            .OrderByDescending(m => m.DeletedAt)
            .Take(50)
            .Select(m => new DeletedRecordViewModel
            {
                Id = m.Id.ToString(),
                Title = m.Member.Name + " - " + m.Plan.Name,
                Subtitle = BidiFormat.Ltr("Ends " + m.EndDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
                DeletedAt = m.DeletedAt
            })
            .ToListAsync();

        var bookings = await _recycleBin.All<MemberSession>()
            .Where(b => b.IsDeleted && (term == null || (b.Member.Name.ToLower().Contains(term) || b.Session.Description.ToLower().Contains(term))))
            .OrderByDescending(b => b.DeletedAt)
            .Take(50)
            .Select(b => new DeletedRecordViewModel
            {
                Id = b.Id.ToString(),
                Title = b.Member.Name + " - " + b.Session.Description,
                Subtitle = BidiFormat.Ltr("Session starts " + b.Session.StartDate.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)),
                DeletedAt = b.DeletedAt
            })
            .ToListAsync();

        var users = await _recycleBin.All<ApplicationUser>()
            .Where(u => u.IsDeleted && (term == null || ((u.FristName + " " + u.LastName).ToLower().Contains(term) || u.Email.ToLower().Contains(term))))
            .OrderByDescending(u => u.DeletedAt)
            .Take(50)
            .Select(u => new DeletedRecordViewModel
            {
                Id = u.Id,
                Title = u.FristName + " " + u.LastName,
                Subtitle = u.Email,
                DeletedAt = u.DeletedAt
            })
            .ToListAsync();

        return new RecycleBinViewModel
        {
            Groups = new List<DeletedGroupViewModel>
            {
                new() { Type = UserType, Heading = "Accounts", EmptyText = "No deleted accounts.", Items = users },
                new() { Type = MemberType, Heading = "Members", EmptyText = "No deleted members.", Items = members },
                new() { Type = TrainerType, Heading = "Trainers", EmptyText = "No deleted trainers.", Items = trainers },
                new() { Type = SessionType, Heading = "Sessions", EmptyText = "No deleted sessions.", Items = sessions },
                new() { Type = PlanType, Heading = "Plans", EmptyText = "No deleted plans.", Items = plans },
                new() { Type = MembershipType, Heading = "Memberships", EmptyText = "No deleted memberships.", Items = memberships },
                new() { Type = BookingType, Heading = "Bookings", EmptyText = "No deleted bookings.", Items = bookings }
            }
        };
    }

    public async Task<Result> RestoreAsync(string type, string id)
    {
        return type switch
        {
            MemberType => await RestoreMemberAsync(id),
            TrainerType => await RestoreTrainerAsync(id),
            SessionType => await RestoreSessionAsync(id),
            PlanType => await RestorePlanAsync(id),
            MembershipType => await RestoreMembershipAsync(id),
            BookingType => await RestoreBookingAsync(id),
            UserType => await RestoreUserAsync(id),
            _ => Result.Validation("Unknown record type.")
        };
    }

    private async Task<Result> RestoreMemberAsync(string id)
    {
        if (!int.TryParse(id, out var memberId))
            return Result.Validation("Invalid member id.");

        var member = await _recycleBin.All<Member>().FirstOrDefaultAsync(m => m.Id == memberId && m.IsDeleted);
        if (member is null)
            return Result.NotFound("That member is not in the recycle bin.");

        var healthRecord = await _recycleBin.All<HealthRecord>()
            .FirstOrDefaultAsync(h => h.MemberId == memberId && h.IsDeleted);

        member.IsDeleted = false;
        member.DeletedAt = null;
        if (healthRecord is not null)
        {
            healthRecord.IsDeleted = false;
            healthRecord.DeletedAt = null;
        }

        // Deleting a member also disables the login linked to it, so restoring the member
        // has to switch that login back on, otherwise the person still cannot sign in.
        await ReactivateLinkedAccountAsync(member.ApplicationUserId);

        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Result> RestoreTrainerAsync(string id)
    {
        if (!int.TryParse(id, out var trainerId))
            return Result.Validation("Invalid trainer id.");

        var trainer = await _recycleBin.All<Trainer>().FirstOrDefaultAsync(t => t.Id == trainerId && t.IsDeleted);
        if (trainer is null)
            return Result.NotFound("That trainer is not in the recycle bin.");

        trainer.IsDeleted = false;
        trainer.DeletedAt = null;

        // Deleting a trainer also disables the login linked to it, so restoring the trainer
        // has to switch that login back on, otherwise the person still cannot sign in.
        await ReactivateLinkedAccountAsync(trainer.ApplicationUserId);

        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task ReactivateLinkedAccountAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return;

        var user = await _recycleBin.All<ApplicationUser>()
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return;

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.LockoutEnd = null;
    }

    private async Task<Result> RestoreSessionAsync(string id)
    {
        if (!int.TryParse(id, out var sessionId))
            return Result.Validation("Invalid session id.");

        var session = await _recycleBin.All<Session>()
            .Include(s => s.Trainer)
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.IsDeleted);

        if (session is null)
            return Result.NotFound("That session is not in the recycle bin.");
        if (session.Trainer.IsDeleted)
            return Result.Validation("Restore the trainer first: this session's trainer is still deleted.");
        if (session.Category.IsDeleted)
            return Result.Validation("This session's category is deleted, so the session cannot be restored.");

        session.IsDeleted = false;
        session.DeletedAt = null;
        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Result> RestorePlanAsync(string id)
    {
        if (!int.TryParse(id, out var planId))
            return Result.Validation("Invalid plan id.");

        var plan = await _recycleBin.All<Plan>().FirstOrDefaultAsync(p => p.Id == planId && p.IsDeleted);
        if (plan is null)
            return Result.NotFound("That plan is not in the recycle bin.");

        plan.IsDeleted = false;
        plan.DeletedAt = null;
        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Result> RestoreMembershipAsync(string id)
    {
        if (!int.TryParse(id, out var membershipId))
            return Result.Validation("Invalid membership id.");

        var membership = await _recycleBin.All<MemberShip>()
            .FirstOrDefaultAsync(m => m.Id == membershipId && m.IsDeleted);
        if (membership is null)
            return Result.NotFound("That membership is not in the recycle bin.");

        var member = await _recycleBin.All<Member>().FirstOrDefaultAsync(m => m.Id == membership.MemberId);
        if (member is null || member.IsDeleted)
            return Result.Validation("Restore the member first: this membership belongs to a deleted member.");

        var hasOtherActiveMembership = await _recycleBin.All<MemberShip>()
            .AnyAsync(m => m.Id != membershipId
                           && m.MemberId == membership.MemberId
                           && !m.IsDeleted
                           && m.CreatedAt <= DateTime.Now
                           && m.EndDate > DateTime.Now);
        if (hasOtherActiveMembership)
            return Result.Validation("This member already has an active membership, so this one cannot be restored.");

        membership.IsDeleted = false;
        membership.DeletedAt = null;
        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Result> RestoreBookingAsync(string id)
    {
        if (!int.TryParse(id, out var bookingId))
            return Result.Validation("Invalid booking id.");

        var booking = await _recycleBin.All<MemberSession>()
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.IsDeleted);
        if (booking is null)
            return Result.NotFound("That booking is not in the recycle bin.");

        var member = await _recycleBin.All<Member>().FirstOrDefaultAsync(m => m.Id == booking.MemberId);
        if (member is null || member.IsDeleted)
            return Result.Validation("Restore the member first: this booking belongs to a deleted member.");

        var session = await _recycleBin.All<Session>()
            .Include(s => s.Trainer)
            .FirstOrDefaultAsync(s => s.Id == booking.SessionId);
        if (session is null || session.IsDeleted)
            return Result.Validation("Restore the session first: this booking belongs to a deleted session.");
        if (session.Trainer.IsDeleted)
            return Result.Validation("Restore the trainer first: this booking's session belongs to a deleted trainer.");
        if (session.StartDate <= DateTime.Now)
            return Result.Validation("That session has already started, so the booking cannot be restored.");

        var isAlreadyBooked = await _recycleBin.All<MemberSession>()
            .AnyAsync(b => b.Id != bookingId
                           && b.SessionId == booking.SessionId
                           && b.MemberId == booking.MemberId
                           && !b.IsDeleted);
        if (isAlreadyBooked)
            return Result.Validation("That member is already booked on this session.");

        var bookedSlots = await _recycleBin.All<MemberSession>()
            .CountAsync(b => b.SessionId == booking.SessionId && !b.IsDeleted);
        if (bookedSlots >= session.Capacity)
            return Result.Validation("That session is full, so the booking cannot be restored.");

        var hasActiveMembership = await _recycleBin.All<MemberShip>()
            .AnyAsync(m => m.MemberId == booking.MemberId
                           && !m.IsDeleted
                           && m.CreatedAt <= DateTime.Now
                           && m.EndDate > DateTime.Now);
        if (!hasActiveMembership)
            return Result.Validation("That member has no active membership, so the booking cannot be restored.");

        booking.IsDeleted = false;
        booking.DeletedAt = null;
        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Result> RestoreUserAsync(string id)
    {
        var user = await _recycleBin.All<ApplicationUser>()
            .FirstOrDefaultAsync(u => u.Id == id && u.IsDeleted);
        if (user is null)
            return Result.NotFound("That account is not in the recycle bin.");

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.LockoutEnd = null;

        await _recycleBin.SaveChangesAsync();
        return Result.Ok();
    }
}
