using GymManagementSystem.DAL.Models.Enums;
using Microsoft.AspNetCore.Http;

namespace GymManagementSystem.BLL.ViewModels.TrainerViewModels;

public class TrainerToUpdateViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Phone { get; set; } = default!;

    /// <summary>The trainer's current picture, kept so the edit screen can show it.</summary>
    public string? Photo { get; set; }

    /// <summary>A new picture chosen on the edit screen; null keeps the current one.</summary>
    public IFormFile? PhotoFile { get; set; }

    /// <summary>True when the person asked to go back to the default avatar.</summary>
    public bool RemovePhoto { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public int BuildingNumber { get; set; }
    public string City { get; set; } = default!;
    public string Street { get; set; } = default!;
    public Specialty Specialties { get; set; }
}
