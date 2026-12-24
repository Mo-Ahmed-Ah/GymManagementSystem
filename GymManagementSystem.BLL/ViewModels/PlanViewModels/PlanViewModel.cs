namespace GymManagementSystem.BLL.ViewModels.PlanViewModels;

using System.Globalization;

public class PlanViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? NameAr { get; set; }
    public string? DescriptionAr { get; set; }
    public int DurationDays { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }

    public string DisplayName => Localize(Name, NameAr);
    public string DisplayDescription => Localize(Description, DescriptionAr);

    private static string Localize(string english, string? arabic)
        => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" && !string.IsNullOrWhiteSpace(arabic)
            ? arabic!
            : english;
}
