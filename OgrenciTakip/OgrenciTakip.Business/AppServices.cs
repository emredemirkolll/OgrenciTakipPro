using OgrenciTakip.Business.Services;

namespace OgrenciTakip.Business;

public sealed record AppServices(
    IAuthService Auth,
    IUserService Users,
    ICatalogService Catalog,
    IStudyService Study,
    IStudentService Students,
    IAiQuizService AiQuiz,
    IDashboardService Dashboard,
    IExamService Exams,
    IPlannerService Planner);
