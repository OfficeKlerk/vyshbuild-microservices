namespace VyshBuild.Store.Domain;

//интерфейс для хранилища сдач
public interface ISubmissionRepository
{
    //добавить в хранилище уже сформированную сущность
    void Add(Submission submission);
    
    //получить одну сущность по id
    Submission? GetById(Guid id);
    
    //получить список сдач по id задания
    IReadOnlyList<Submission> GetByAssignment(string assignmentId);
}
