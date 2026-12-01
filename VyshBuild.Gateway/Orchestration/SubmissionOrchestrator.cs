using VyshBuild.Gateway.Clients;
using VyshBuild.Gateway.Contracts;

namespace VyshBuild.Gateway.Orchestration;

//сценарии gateway, которые ходят в оба сервиса: сдать работу и собрать сводку по заданию
public class SubmissionOrchestrator
{
    private readonly StoreClient _store;
    private readonly AnalyzeClient _analyze;

    public SubmissionOrchestrator(StoreClient store, AnalyzeClient analyze)
    {
        _store = store;
        _analyze = analyze;
    }

    //store -> analyze; store недоступен — исключение наружу (503), analyze недоступен — сдача принята без отчёта
    public async Task<SubmitResponse> SubmitAsync(string firstName, string lastName, string assignmentId, string fileName, Stream content)
    {
        SubmissionDto submission = await _store.SubmitAsync(firstName, lastName, assignmentId, fileName, content);

        try
        {
            ReportDto report = await _analyze.CheckAsync(submission.Id);
            return new SubmitResponse(submission, report, null);
        }
        catch (ServiceException ex)
        {
            return new SubmitResponse(submission, null, $"{ex.Message}. Submission is saved, but the build check was not performed.");
        }
    }

    //store -> сдачи по заданию, analyze -> отчёты одним запросом, склейка по submissionId
    public async Task<AssignmentSummary> GetSummaryAsync(string assignmentId)
    {
        IReadOnlyList<SubmissionDto> submissions = await _store.GetByAssignmentAsync(assignmentId);
        if (submissions.Count == 0)
        {
            return new AssignmentSummary(assignmentId, 0, 0, null, new List<SummaryRow>());
        }

        Dictionary<Guid, ReportDto>? reports = null;
        string? warning = null;
        try
        {
            reports = (await _analyze.GetManyAsync(submissions.Select(s => s.Id))).ToDictionary(r => r.SubmissionId);
        }
        catch (ServiceException ex)
        {
            //сдачи всё равно показываем, только без статусов
            warning = $"{ex.Message}. Build statuses are unknown.";
        }

        List<SummaryRow> rows = submissions
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ThenBy(s => s.Timestamp)
            .Select(s => ToRow(s, reports))
            .ToList();

        return new AssignmentSummary(assignmentId, rows.Count, rows.Count(r => r.IsSuccess), warning, rows);
    }

    private static SummaryRow ToRow(SubmissionDto s, Dictionary<Guid, ReportDto>? reports)
    {
        if (reports is null)
        {
            return new SummaryRow(s.Id, s.FirstName, s.LastName, s.FileName, s.Timestamp, "Unknown", false, new List<string>(), null);
        }

        if (!reports.TryGetValue(s.Id, out ReportDto? r))
        {
            return new SummaryRow(s.Id, s.FirstName, s.LastName, s.FileName, s.Timestamp, "NotChecked", false,
                new List<string> { "Submission was never checked" }, null);
        }

        return new SummaryRow(s.Id, s.FirstName, s.LastName, s.FileName, s.Timestamp, r.Status, r.IsSuccess, r.Details, r.CheckedAt);
    }
}
