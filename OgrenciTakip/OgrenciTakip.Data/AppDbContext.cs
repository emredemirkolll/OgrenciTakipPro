using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
        public DbSet<CoachStudentAssignment> CoachStudents => Set<CoachStudentAssignment>();

        public DbSet<AiQuizSet> AiQuizSets => Set<AiQuizSet>();
        public DbSet<AiQuestionItem> AiQuestionItems => Set<AiQuestionItem>();

        public DbSet<StudyTask> StudyTasks => Set<StudyTask>();
        public DbSet<MockExamResult> MockExamResults => Set<MockExamResult>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Users (Bölüm 9 & 9.2: Büyük/küçük harf duyarsız benzersiz e-posta)
            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(150);
                entity.Property(u => u.Email).IsRequired().HasMaxLength(200).UseCollation("NOCASE");
                entity.Property(u => u.PasswordHash).IsRequired();
                entity.HasIndex(u => u.Email).IsUnique();
            });

            // Users 1 - 0..1 StudentProfiles
            modelBuilder.Entity<StudentProfile>(entity =>
            {
                entity.Property(s => s.ExamType).IsRequired().HasMaxLength(50);
                entity.Property(s => s.GradeLevel).IsRequired().HasMaxLength(50);
                entity.HasIndex(s => s.UserId).IsUnique();

                entity.HasOne(s => s.User)
                      .WithOne(u => u.StudentProfile)
                      .HasForeignKey<StudentProfile>(s => s.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // CoachStudents (Koç N - N Öğrenci ilişkisi)
            modelBuilder.Entity<CoachStudentAssignment>(entity =>
            {
                entity.HasOne(cs => cs.CoachUser)
                      .WithMany(u => u.AssignedStudents)
                      .HasForeignKey(cs => cs.CoachUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cs => cs.StudentProfile)
                      .WithMany(s => s.CoachAssignments)
                      .HasForeignKey(cs => cs.StudentProfileId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}