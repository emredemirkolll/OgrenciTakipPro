namespace OgrenciTakip.Business.Services;

public sealed record DashboardCard(string Title, string Value, string Subtitle);

public sealed record DashboardSummary(
    string Headline,
    string Subheadline,
    IReadOnlyList<DashboardCard> Cards);

public interface IDashboardService
{
    DashboardSummary GetSummary(UserSession session);
}
