namespace GymManagementSystem.BLL.ViewModels.PlanViewModels;

using System.Globalization;

public class PlanForDropDownListViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }

    public string DisplayName => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar"
                                 && !string.IsNullOrWhiteSpace(NameAr)
        ? NameAr!
        : Name;
}
