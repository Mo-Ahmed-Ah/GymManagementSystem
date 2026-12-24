namespace GymManagementSystem.BLL.ViewModels.AccountViwModels;

public class ProvisionedLoginViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    /// <summary>Temporary password, returned once so the admin can hand it over. Null when an existing account was linked.</summary>
    public string? Password { get; set; }
    public bool LinkedExistingAccount { get; set; }
    public string Role { get; set; } = string.Empty;
}
