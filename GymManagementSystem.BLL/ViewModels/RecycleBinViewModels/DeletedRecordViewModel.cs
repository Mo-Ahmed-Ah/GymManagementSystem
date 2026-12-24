namespace GymManagementSystem.BLL.ViewModels.RecycleBinViewModels;

public class DeletedRecordViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public DateTime? DeletedAt { get; set; }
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
