namespace GymManagementSystem.BLL.ViewModels.PlanViewModels;

public class PlanToUpdateViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? NameAr { get; set; }
    public string? DescriptionAr { get; set; }
    public int DurationDays { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
}
