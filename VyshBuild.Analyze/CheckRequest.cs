namespace VyshBuild.Analyze;

//тело POST /reports: какую сдачу проверить, всё остальное analyze берёт из store
public record CheckRequest(Guid SubmissionId);
