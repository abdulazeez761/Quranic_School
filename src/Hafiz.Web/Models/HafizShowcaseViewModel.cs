namespace Hafiz.Models;

public class HafizShowcaseViewModel
{
    public List<HafizStoryItem> DatabaseVideos { get; set; } = new();
    public bool HasDatabaseVideos => DatabaseVideos.Count > 0;
}

public class HafizStoryItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryKey { get; set; } = "student";
    public string YoutubeId { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
}
