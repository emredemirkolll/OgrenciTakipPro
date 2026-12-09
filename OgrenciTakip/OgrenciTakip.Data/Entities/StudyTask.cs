using System;

namespace OgrenciTakip.Data.Entities
{
    public class StudyTask
    {
        public int Id { get; set; }
        public int StudentProfileId { get; set; }
        public StudentProfile StudentProfile { get; set; } = null!;

        public int AssignedByUserId { get; set; }
        public User AssignedByUser { get; set; } = null!;

        public string DayOfWeekName { get; set; } = "Pazartesi";
        public string Subject { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public int TargetQuestionCount { get; set; } = 40;
        public string? Notes { get; set; }

        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}