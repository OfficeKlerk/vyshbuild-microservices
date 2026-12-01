namespace VyshBuild.Analyze.Domain;

//интерфейс для хранилища отчётов, у каждой сдачи один актуальный отчёт
public interface IReportRepository
{
    //сохранить отчёт; если по этой сдаче отчёт уже есть — заменить (перепроверка)
    void Save(BuildReport report);
    
    //получить отчёт по id сдачи, null если сдачу не проверяли
    BuildReport? GetBySubmissionId(Guid submissionId);
    
    //получить отчёты по списку id сдач, для сводки по заданию
    IReadOnlyList<BuildReport> GetBySubmissionIds(IReadOnlyCollection<Guid> submissionIds);
}
