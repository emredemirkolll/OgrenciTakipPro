using System;
using System.Collections.Generic;

namespace OgrenciTakip.Data.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public StudentProfile? StudentProfile { get; set; }
        public List<CoachStudentAssignment> AssignedStudents { get; set; } = new();
    }
}