namespace GymManagementSystem.BLL.ViewModels.TrainerViewModels;

public class TrainerDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Phone { get; set; } = default!;
    public string Specialties { get; set; } = default!;
    public string Address { get; set; } = default!;
    public string DateOfBirth { get; set; } = default!;

    /// <summary>True when this trainer already has a login account linked to the record.</summary>
    public bool HasLogin { get; set; }
}
