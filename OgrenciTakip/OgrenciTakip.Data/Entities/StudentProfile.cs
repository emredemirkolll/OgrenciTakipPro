using System;
using System.Collections.Generic;

namespace OgrenciTakip.Data.Entities
{
    public class StudentProfile
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public string ExamType { get; set; } = string.Empty; // Örn: YKS, KPSS
        public string GradeLevel { get; set; } = string.Empty; // Örn: 12. Sınıf, Mezun
        public string? PhoneNumber { get; set; }
        public string? GoalDescription { get; set; }
        public DateTime? TargetExamDate { get; set; }

        public List<CoachStudentAssignment> CoachAssignments { get; set; } = new();
    }
}