using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class StudyService : IStudyService
{
    private readonly AppDbContext _db;

    public StudyService(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<StudyLogItem> GetMyLogs(int userId)
    {
        return _db.StudyLogs
            .AsNoTracking()
            .Where(l => l.StudentProfile.UserId == userId)
            .OrderByDescending(l => l.StudyDate)
            .ThenByDescending(l => l.Id)
            .Select(l => new StudyLogItem(l.Id, l.StudyDate, l.Topic.Course.Name, l.Topic.Name,
                                          l.Minutes, l.QuestionsSolved, l.Note))
            .ToList();
    }

    public OperationResult AddLog(int userId, int topicId, DateTime date, int minutes, int questions, string? note)
    {
        if (minutes <= 0 && questions <= 0)
            return new OperationResult(false, "Süre veya çözülen soru sayısı 0'dan büyük olmalıdır.");
        if (minutes < 0 || minutes > 1440)
            return new OperationResult(false, "Süre 0 ile 1440 dakika arasında olmalıdır.");
        if (questions < 0 || questions > 2000)
            return new OperationResult(false, "Soru sayısı 0 ile 2000 arasında olmalıdır.");

        var profile = _db.StudentProfiles.FirstOrDefault(s => s.UserId == userId);
        if (profile is null)
            return new OperationResult(false, "Öğrenci profili bulunamadı.");
        if (!_db.Topics.Any(t => t.Id == topicId))
            return new OperationResult(false, "Seçilen konu bulunamadı.");

        _db.StudyLogs.Add(new StudyLog
        {
            StudentProfileId = profile.Id,
            TopicId = topicId,
            StudyDate = date.Date,
            Minutes = minutes,
            QuestionsSolved = questions,
            Note = (note ?? string.Empty).Trim()
        });
        _db.SaveChanges();
        return new OperationResult(true, "Çalışma kaydı eklendi.");
    }

    public OperationResult UpdateLog(int userId, int logId, int minutes, int questions, string? note)
    {
        if (minutes <= 0 && questions <= 0)
            return new OperationResult(false, "Süre veya çözülen soru sayısı 0'dan büyük olmalıdır.");
        if (minutes < 0 || minutes > 1440)
            return new OperationResult(false, "Süre 0 ile 1440 dakika arasında olmalıdır.");
        if (questions < 0 || questions > 2000)
            return new OperationResult(false, "Soru sayısı 0 ile 2000 arasında olmalıdır.");

        var log = _db.StudyLogs
            .Include(l => l.StudentProfile)
            .FirstOrDefault(l => l.Id == logId && l.StudentProfile.UserId == userId);
        if (log is null)
            return new OperationResult(false, "Kayıt bulunamadı veya düzenleme yetkiniz yok.");

        log.Minutes = minutes;
        log.QuestionsSolved = questions;
        log.Note = (note ?? string.Empty).Trim();
        _db.SaveChanges();
        return new OperationResult(true, "Çalışma kaydı güncellendi.");
    }

    public OperationResult DeleteLog(int userId, int logId)
    {
        var log = _db.StudyLogs
            .Include(l => l.StudentProfile)
            .FirstOrDefault(l => l.Id == logId && l.StudentProfile.UserId == userId);
        if (log is null)
            return new OperationResult(false, "Kayıt bulunamadı veya silme yetkiniz yok.");

        _db.StudyLogs.Remove(log);
        _db.SaveChanges();
        return new OperationResult(true, "Çalışma kaydı silindi.");
    }
}
