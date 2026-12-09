using System;

namespace OgrenciTakip.Data.Entities
{
    public class MockExamResult
    {
        public int Id { get; set; }
        public int StudentProfileId { get; set; }
        public StudentProfile StudentProfile { get; set; } = null!;

        public string ExamName { get; set; } = string.Empty; // Örn: Özdebir TYT-1
        public string ExamType { get; set; } = "YKS";        // YKS, LGS, KPSS, DGS
        public string Subject { get; set; } = "Genel";       // Genel, Matematik, Türkçe, Fen vb.
        public DateTime ExamDate { get; set; } = DateTime.Today;

        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int EmptyCount { get; set; }
        public double NetScore { get; set; }
    }
}