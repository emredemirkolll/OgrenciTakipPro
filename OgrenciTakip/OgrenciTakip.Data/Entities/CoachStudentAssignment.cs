using System;

namespace OgrenciTakip.Data.Entities
{
    public class CoachStudentAssignment
    {
        public int Id { get; set; }
        public int CoachUserId { get; set; }
        public User CoachUser { get; set; } = null!;

        public int StudentProfileId { get; set; }
        public StudentProfile StudentProfile { get; set; } = null!;

        public bool IsActive { get; set; } = true;
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    }
}