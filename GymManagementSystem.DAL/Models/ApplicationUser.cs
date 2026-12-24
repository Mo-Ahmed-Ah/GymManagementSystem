using Microsoft.AspNetCore.Identity;

namespace GymManagementSystem.DAL.Models;

public class ApplicationUser : IdentityUser
{
    public string FristName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Member? Member { get; set; }
    public Trainer? Trainer { get; set; }
}
