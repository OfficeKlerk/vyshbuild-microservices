namespace VyshBuild.Analyze.Domain;

//отчёт о проверке сдачи на сборку
public class BuildReport
{
    public Guid SubmissionId { get; }
    public BuildStatus Status { get; }
    public IReadOnlyList<string> Details { get; }
    public DateTime CheckedAt { get; }
    
    public bool IsSuccess => Status == BuildStatus.Success;

    public BuildReport(Guid submissionId, BuildStatus status, IReadOnlyList<string> details, DateTime checkedAt)
    {
        SubmissionId = submissionId;
        Status = status;
        Details = details;
        CheckedAt = checkedAt;
    }
}
