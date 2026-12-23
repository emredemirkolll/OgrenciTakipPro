namespace OgrenciTakip.Data.Entities;

public class Course : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
}
