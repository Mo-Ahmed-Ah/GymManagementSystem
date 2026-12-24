namespace GymManagementSystem.BLL.ViewModels.MembershipViewModels;

using System.Globalization;

public class MembershipViewModel
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public int PlanId { get; set; }
    public string MemberName { get; set; } = default!;
    public string PlanName { get; set; } = default!;
    public string? PlanNameAr { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public string PlanDisplayName => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar"
                                     && !string.IsNullOrWhiteSpace(PlanNameAr)
        ? PlanNameAr!
        : PlanName;
}
