namespace GymManagementSystem.BLL.ViewModels.AccountViwModels;

public class ProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public int? MemberId { get; set; }
    public bool HasPhoto { get; set; }
}
