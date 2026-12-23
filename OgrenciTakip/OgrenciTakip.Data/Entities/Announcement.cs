namespace OgrenciTakip.Data.Entities;

public class Announcement : BaseEntity
{
    public string AuthorName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
