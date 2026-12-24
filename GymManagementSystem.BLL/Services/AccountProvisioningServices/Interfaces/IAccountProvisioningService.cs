using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;

namespace GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;

public interface IAccountProvisioningService
{
    Task<Result<ProvisionedLoginViewModel>> EnsureMemberAccountAsync(int memberId);
    Task<Result<ProvisionedLoginViewModel>> EnsureTrainerAccountAsync(int trainerId);
    Task<Result> DeactivateLinkedAccountAsync(string? userId);

    /// <summary>Keeps the login's email, name and phone in step with an edited member record.</summary>
    Task<Result> SyncMemberAccountAsync(int memberId);

    /// <summary>Keeps the login's email, name and phone in step with an edited trainer record.</summary>
    Task<Result> SyncTrainerAccountAsync(int trainerId);

    /// <summary>Keeps the member or trainer record's email in step when the person changes their own email.</summary>
    Task<Result> SyncRecordEmailFromAccountAsync(string userId, string email);
}
