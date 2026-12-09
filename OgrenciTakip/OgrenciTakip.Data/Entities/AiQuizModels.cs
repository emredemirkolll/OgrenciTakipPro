using System;
using System.Collections.Generic;

namespace OgrenciTakip.Data.Entities
{
    public class AiQuizSet
    {
        public int Id { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;

        public string ExamType { get; set; } = "YKS";
        public string Subject { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public string Difficulty { get; set; } = "Orta";
        public int? ScorePercent { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<AiQuestionItem> Questions { get; set; } = new List<AiQuestionItem>();
    }

    public class AiQuestionItem
    {
        public int Id { get; set; }
        public int QuizSetId { get; set; }
        public AiQuizSet QuizSet { get; set; } = null!;

        public int QuestionOrder { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public string OptionA { get; set; } = string.Empty;
        public string OptionB { get; set; } = string.Empty;
        public string OptionC { get; set; } = string.Empty;
        public string OptionD { get; set; } = string.Empty;
        public string OptionE { get; set; } = string.Empty;

        public string CorrectOption { get; set; } = "A";
        public string Explanation { get; set; } = string.Empty;
        public string? StudentSelectedOption { get; set; }
    }
}