using VyshBuild.Store.Domain;

namespace VyshBuild.Store.Application;

//сценарии сервиса хранения: принять сдачу, выдать сдачу, список по заданию и файл
public class SubmissionService
{
    private readonly ISubmissionRepository _submissionRepository;
    private readonly IFileStorage _fileStorage;

    public SubmissionService(ISubmissionRepository submissionRepository, IFileStorage fileStorage)
    {
        _submissionRepository = submissionRepository;
        _fileStorage = fileStorage;
    }

    public Submission Submit(string firstName, string lastName, string assignmentId, string fileName, Stream fileStream)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("First name is required.", nameof(firstName));
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Last name is required.", nameof(lastName));
        }

        if (string.IsNullOrWhiteSpace(assignmentId))
        {
            throw new ArgumentException("Assignment id is required.", nameof(assignmentId));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name is required.", nameof(fileName));
        }
        
        Submission submission = new Submission(Guid.NewGuid(), firstName, lastName,
                                                assignmentId, fileName, DateTime.UtcNow);
        
        _fileStorage.Save(submission.Id, fileStream);
        _submissionRepository.Add(submission);
        
        return submission;
    }

    public Submission? GetById(Guid id)
    {
        return _submissionRepository.GetById(id);
    }

    public IReadOnlyList<Submission> GetByAssignment(string assignmentId)
    {
        return _submissionRepository.GetByAssignment(assignmentId);
    }

    public SubmissionFile? GetFile(Guid id)
    {
        Submission? submission = _submissionRepository.GetById(id);
        if (submission is null)
        {
            return null;   
        }

        Stream? content = _fileStorage.Load(id);
        if (content is null)
        {
            return null;   
        }

        return new SubmissionFile(content, submission.FileName);
    }
}