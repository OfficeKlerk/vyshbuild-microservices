using System.Text.Json;
using System.Text.Json.Serialization;
using VyshBuild.Analyze.Domain;

namespace VyshBuild.Analyze.Infrastructure;

//хранение отчётов в json-файле, у каждой сдачи один отчёт
public class JsonReportRepository : IReportRepository
{
    //статус пишем строкой ("Failed"), а не числом
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly object _lock;

    public JsonReportRepository(string filePath)
    {
        _filePath = filePath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
        _lock = new object();
    }

    //сохранение в json файл, старый отчёт по этой сдаче заменяется
    public void Save(BuildReport report)
    {
        lock (_lock)
        {
            List<BuildReport> reports = ReadAll();
            reports.RemoveAll(r => r.SubmissionId == report.SubmissionId);
            reports.Add(report);

            string json = JsonSerializer.Serialize(reports, Options);
            File.WriteAllText(_filePath, json);
        }
    }

    public BuildReport? GetBySubmissionId(Guid submissionId)
    {
        lock (_lock)
        {
            return ReadAll().FirstOrDefault(r => r.SubmissionId == submissionId);
        }
    }

    public IReadOnlyList<BuildReport> GetBySubmissionIds(IReadOnlyCollection<Guid> submissionIds)
    {
        lock (_lock)
        {
            return ReadAll().Where(r => submissionIds.Contains(r.SubmissionId)).ToList();
        }
    }

    //читаем всю джейсонину
    private List<BuildReport> ReadAll()
    {
        if (!File.Exists(_filePath))
        {
            return new List<BuildReport>();
        }

        string json = File.ReadAllText(_filePath);
        return JsonSerializer.Deserialize<List<BuildReport>>(json, Options) ?? new List<BuildReport>();
    }
}
