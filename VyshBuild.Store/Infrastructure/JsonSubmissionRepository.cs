using System.Text.Json;
using VyshBuild.Store.Domain;

namespace VyshBuild.Store.Infrastructure;

//хранение сдач в json-файле
public class JsonSubmissionRepository : ISubmissionRepository
{
    private readonly string _filePath;
    private readonly object _lock;

    public JsonSubmissionRepository(string filePath)
    {
        _filePath = filePath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
        _lock = new object();
    }

    public void Add(Submission submission)
    {
        //чтобы при одновременном добавлении данные не затирались
        lock (_lock)
        {
            //каждый раз получаем все объекты и добавляем новый
            List<Submission> submissions = ReadAll();
            submissions.Add(submission);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(submissions));
        }
    }

    public Submission? GetById(Guid id)
    {
        lock (_lock)
        {
            return ReadAll().FirstOrDefault(s => s.Id == id);
        }
    }

    public IReadOnlyList<Submission> GetByAssignment(string assignmentId)
    {
        lock (_lock)
        {
            return ReadAll().Where(s => s.AssignmentId == assignmentId) .ToList();
        }
    }
    
    //чтение всей джейсонины
    private List<Submission> ReadAll()
    {
        if (!File.Exists(_filePath))
        {
            return new List<Submission>();
        }

        string json = File.ReadAllText(_filePath);
        return JsonSerializer.Deserialize<List<Submission>>(json) ?? new List<Submission>();
    }
}