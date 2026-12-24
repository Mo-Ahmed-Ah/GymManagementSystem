namespace GymManagementSystem.DAL.Models;

public abstract class BaseEntity
{
    public int Id { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdateAt { get; set; }

    /// <summary>Soft delete marker: the row stays in the database but is hidden from normal queries.</summary>
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
