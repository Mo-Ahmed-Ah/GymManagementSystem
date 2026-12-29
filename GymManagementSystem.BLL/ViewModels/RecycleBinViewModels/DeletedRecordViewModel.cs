namespace GymManagementSystem.BLL.ViewModels.RecycleBinViewModels;

public class DeletedRecordViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public DateTime? DeletedAt { get; set; }

    // The details column is composed by the view so the phrase, the date format and the money
    // follow the page language. A single English sentence built here could not be translated
    // and showed ISO dates and "EGP / 60 days" inside Arabic pages.
    public string? DetailLabelKey { get; set; }
    public DateTime? DetailDate { get; set; }
    public bool DetailDateHasTime { get; set; }
    public decimal? DetailPrice { get; set; }
    public int? DetailDays { get; set; }
}

public class DeletedGroupViewModel
{
    public string Type { get; set; } = string.Empty;
    public string Heading { get; set; } = string.Empty;
    public string EmptyText { get; set; } = string.Empty;
    public List<DeletedRecordViewModel> Items { get; set; } = new();
}

public class RecycleBinViewModel
{
    public List<DeletedGroupViewModel> Groups { get; set; } = new();
    public int Total => Groups.Sum(g => g.Items.Count);
}
