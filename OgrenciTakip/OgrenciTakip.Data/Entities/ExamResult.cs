namespace OgrenciTakip.Data.Entities;

public class ExamResult : BaseEntity
{
    public int StudentProfileId { get; set; }
    public StudentProfile StudentProfile { get; set; } = null!;

    public string ExamName { get; set; } = string.Empty;
    public string ExamType { get; set; } = "TYT"; // TYT, AYT, LGS, Klasik
    public string? Field { get; set; } // AYT için: Sayısal, Eşit Ağırlık, Sözel, Dil
    public DateTime ExamDate { get; set; }

    public int TotalQuestions { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public double NetScore { get; set; }
}
