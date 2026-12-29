using Microsoft.AspNetCore.Http;

namespace GymManagementSystem.BLL.ViewModels.MemberViewModels;

public class MemberToUpdateViewModel
{
    public int Id { get; set; }
    public string? Name { get; set; } = default!;
    public string? Photo { get; set; } = default!;

    /// <summary>New picture chosen on the edit screen; null keeps the current one.</summary>
    public IFormFile? PhotoFile { get; set; }

    /// <summary>True when the person asked to go back to the default avatar.</summary>
    public bool RemovePhoto { get; set; }

    public string Email { get; set; } = default!;
    public string Phone { get; set; } = default!;
    public DateOnly DateOfBirth { get; set; }
    public int BuildingNumber { get; set; }
    public string City { get; set; } = default!;
    public string Street { get; set; } = default!;
    public string Gender { get; set; } = default!;

    // Health record fields, edited on the same screen.
    public decimal? Height { get; set; }
    public decimal? Weight { get; set; }
    public string? BloodType { get; set; }
    public string? Note { get; set; }
}
