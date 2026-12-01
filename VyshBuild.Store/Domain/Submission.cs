namespace VyshBuild.Store.Domain;

//сущность сдачи
public class Submission
{
    public Guid Id { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public string AssignmentId { get; }
    public string FileName { get; }
    public DateTime Timestamp { get; } //в UTC

    public Submission(Guid id, string firstName, string lastName, string assignmentId, string fileName, DateTime timestamp)
    {
        Id = id;
        FirstName = firstName;
        LastName = lastName;
        AssignmentId = assignmentId;
        FileName = fileName;
        Timestamp = timestamp;
    }
}