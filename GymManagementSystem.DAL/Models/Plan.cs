using GymManagementSystem.DAL.Models;
namespace GymManagementSystem.DAl.Models;

public class Plan : BaseEntity
{
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? NameAr { get; set; }
    public string? DescriptionAr { get; set; }
    public int DurationDays { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }   // soft-delete flag
    public ICollection<MemberShip> MemberShips { get; set; } = default!;
}
