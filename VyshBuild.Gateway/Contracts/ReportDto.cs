namespace VyshBuild.Gateway.Contracts;

//отчёт в том виде, в каком его отдаёт analyze; статус строкой: Success, Failed, Error
public record ReportDto(Guid SubmissionId, string Status, IReadOnlyList<string> Details, DateTime CheckedAt, bool IsSuccess);
