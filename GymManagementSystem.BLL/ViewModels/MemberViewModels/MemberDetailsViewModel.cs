namespace GymManagementSystem.BLL.ViewModels.MemberViewModels;

public class MemberDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Gender { get; set; } = default!;
    public string? Phone { get; set; }
    public string? Photo { get; set; }
    public string? PlanName { get; set; }
    public string? MembershipStartDate { get; set; }
    public string? MembershipEndDate { get; set; }
    public bool MembershipIsActive { get; set; }
    public string? DateOfBirth { get; set; }

    public string Address { get; set; } = default!;

    /// <summary>True when this member already has a login account linked to the record.</summary>
    public bool HasLogin { get; set; }

}
