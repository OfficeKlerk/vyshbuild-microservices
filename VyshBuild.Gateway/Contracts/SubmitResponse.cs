namespace VyshBuild.Gateway.Contracts;

//ответ на сдачу: report = null и warning, если analyze был недоступен
public record SubmitResponse(SubmissionDto Submission, ReportDto? Report, string? Warning);
