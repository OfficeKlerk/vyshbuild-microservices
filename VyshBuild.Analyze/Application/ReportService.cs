using VyshBuild.Analyze.Domain;
using VyshBuild.Analyze.Domain.Rules;

namespace VyshBuild.Analyze.Application;

//сценарии сервиса анализа: проверить сдачу, выдать отчёт, выдать отчёты по списку сдач
public class ReportService
{
    private readonly IStoreClient _store;
    private readonly IReportRepository _reports;
    private readonly IReadOnlyList<IBuildRule> _rules;

    public ReportService(IStoreClient store, IReportRepository reports, IEnumerable<IBuildRule> rules)
    {
        _store = store;
        _reports = reports;
        _rules = rules.ToList();
    }

    //проверить сдачу и сохранить отчёт; null если сдачи нет в store
    public async Task<BuildReport?> CheckAsync(Guid submissionId)
    {
        StoreFile? storeFile;
        try
        {
            storeFile = await _store.GetFileAsync(submissionId);
        }
        catch (StoreUnavailableException ex)
        {
            //store недоступен — проверка не выполнена, сохраняем Error, чтобы было видно в сводке
            BuildReport errorReport = new BuildReport(
                submissionId,
                BuildStatus.Error,
                new List<string> { $"Store unavailable: {ex.Message}" },
                DateTime.UtcNow);

            //не затираем настоящий результат прошлой проверки: Error сохраняем, только если отчёта ещё нет
            if (_reports.GetBySubmissionId(submissionId) is null)
            {
                _reports.Save(errorReport);
            }

            return errorReport;
        }
        
        if (storeFile is null)
        {
            return null;
        }
        
        SubmissionArtifact artifact = ArtifactParser.Parse(storeFile);
        List<string> details = new List<string>();
        BuildStatus status = BuildStatus.Success;

        //правила зависят друг от друга, поэтому останавливаемся на первой неудаче
        foreach (IBuildRule rule in _rules)
        {
            RuleResult result = rule.Check(artifact);
            details.Add(result.Message);
            if (!result.Passed)
            {
                status = BuildStatus.Failed;
                break;
            }
        }
        
        BuildReport report = new BuildReport(submissionId, status, details, DateTime.UtcNow);
        _reports.Save(report);
        return report;
    }

    public BuildReport? GetBySubmissionId(Guid submissionId)
    {
        return _reports.GetBySubmissionId(submissionId);
    }

    public IReadOnlyList<BuildReport> GetBySubmissionIds(IReadOnlyCollection<Guid> submissionIds)
    {
        return _reports.GetBySubmissionIds(submissionIds);
    }
}
