namespace OgrenciTakip.Data.Entities;

// Tüm varlıkların ortak atası (kalıtım): her tabloda Id ve oluşturulma tarihi var.
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
