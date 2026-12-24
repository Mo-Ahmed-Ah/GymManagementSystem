namespace GymManagementSystem.BLL.ViewModels.TrainerViewModels;

public class TrainerViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Phone { get; set; } = default!;
    public string Specialties { get; set; } = default!;

    /// <summary>True when the trainer has a login account linked to the record.</summary>
    public bool HasLogin { get; set; }
}
