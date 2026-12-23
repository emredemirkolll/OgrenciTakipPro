namespace OgrenciTakip.Business.Scoring;

// Strateji Deseni (Strategy Pattern): Sınav türüne göre soru sayısı, boş hesabı ve net kuralı.
public interface IExamScoringStrategy
{
    string ExamType { get; }
    int? FixedTotalQuestions { get; }
    bool RequiresField { get; }
    string RuleDescription { get; }
    double CalculateNet(int correct, int wrong);
}

public sealed class FourWrongOneRightStrategy : IExamScoringStrategy
{
    public FourWrongOneRightStrategy(string examType, int fixedTotal, bool requiresField)
    {
        ExamType = examType;
        FixedTotalQuestions = fixedTotal;
        RequiresField = requiresField;
    }

    public string ExamType { get; }
    public int? FixedTotalQuestions { get; }
    public bool RequiresField { get; }
    public string RuleDescription => $"{FixedTotalQuestions} soru • 4 yanlış 1 doğruyu götürür";
    public double CalculateNet(int correct, int wrong) => Math.Round(correct - (wrong / 4.0), 2);
}

public sealed class ThreeWrongOneRightStrategy : IExamScoringStrategy
{
    public string ExamType => "LGS";
    public int? FixedTotalQuestions => 90;
    public bool RequiresField => false;
    public string RuleDescription => "90 soru • 3 yanlış 1 doğruyu götürür";
    public double CalculateNet(int correct, int wrong) => Math.Round(correct - (wrong / 3.0), 2);
}

public sealed class NoPenaltyStrategy : IExamScoringStrategy
{
    public string ExamType => "Klasik";
    public int? FixedTotalQuestions => null;
    public bool RequiresField => false;
    public string RuleDescription => "Serbest soru sayısı • Yanlış doğruyu götürmez";
    public double CalculateNet(int correct, int wrong) => correct;
}

public static class ExamScoringFactory
{
    public static readonly string[] AytFields = { "Sayısal", "Eşit Ağırlık", "Sözel", "Dil" };

    private static readonly Dictionary<string, IExamScoringStrategy> Strategies =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["TYT"] = new FourWrongOneRightStrategy("TYT", fixedTotal: 120, requiresField: false),
            ["AYT"] = new FourWrongOneRightStrategy("AYT", fixedTotal: 80, requiresField: true),
            ["LGS"] = new ThreeWrongOneRightStrategy(),
            ["Klasik"] = new NoPenaltyStrategy()
        };

    public static IReadOnlyList<IExamScoringStrategy> All => Strategies.Values.ToList();

    public static IExamScoringStrategy Resolve(string examType)
        => Strategies.TryGetValue(examType ?? "TYT", out var s) ? s : Strategies["TYT"];
}
