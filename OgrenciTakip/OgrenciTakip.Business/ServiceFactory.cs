using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data;

namespace OgrenciTakip.Business
{
    public static class ServiceFactory
    {
        public static AppDbContext CreateDbContext(string connectionString)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;

            return new AppDbContext(options);
        }

        public static AuthService CreateAuthService(string connectionString)
        {
            var db = CreateDbContext(connectionString);
            return new AuthService(db);
        }

        public static StudentManagementService CreateStudentManagementService(string connectionString)
        {
            var db = CreateDbContext(connectionString);
            return new StudentManagementService(db);
        }
        public static AiQuizService CreateAiQuizService(string connectionString, string apiKey)
        {
            var db = CreateDbContext(connectionString);
            return new AiQuizService(db, apiKey);
        }
        public static StudyPlanService CreateStudyPlanService(string connectionString)
        {
            var db = CreateDbContext(connectionString);
            return new StudyPlanService(db);
        }
        public static MockExamService CreateMockExamService(string connectionString)
        {
            var db = CreateDbContext(connectionString);
            return new MockExamService(db);
        }
    }

}   
