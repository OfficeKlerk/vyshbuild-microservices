namespace VyshBuild.Gateway.Contracts;

//сводка по заданию для преподавателя; Warning заполнен, если analyze недоступен
public record AssignmentSummary(string AssignmentId, int Total, int Successful, string? Warning, IReadOnlyList<SummaryRow> Submissions);
