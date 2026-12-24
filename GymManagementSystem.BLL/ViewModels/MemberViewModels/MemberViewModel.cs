namespace GymManagementSystem.BLL.ViewModels.MemberViewModels;

public class MemberViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Gender { get; set; } = default!;
    public string? Phone { get; set; }
    public string? Photo { get; set; }
    public int? HealthRecordId { get; set; }

    /// <summary>True when the member has a login account linked to the record.</summary>
    public bool HasLogin { get; set; }
}
