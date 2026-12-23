namespace OgrenciTakip.Data.Entities;

public class Topic : BaseEntity
{
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
}
