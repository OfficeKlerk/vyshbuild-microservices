namespace VyshBuild.Gateway.Contracts;

//строка сводки: сдача из store, склеенная с отчётом из analyze
//Status: Success, Failed, Error, NotChecked (отчёта нет), Unknown (analyze сейчас недоступен)
public record SummaryRow(
    Guid SubmissionId,
    string FirstName,
    string LastName,
    string FileName,
    DateTime SubmittedAt,
    string Status,
    bool IsSuccess,
    IReadOnlyList<string> Details,
    DateTime? CheckedAt);
