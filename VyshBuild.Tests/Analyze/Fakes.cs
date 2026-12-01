using System.IO.Compression;
using VyshBuild.Analyze.Application;
using VyshBuild.Analyze.Domain;

namespace VyshBuild.Tests.Analyze;

//store-заглушка: отдаёт заданный файл, null или «недоступен»
public class FakeStoreClient : IStoreClient
{
    private readonly StoreFile? _file;
    private readonly bool _unavailable;

    public FakeStoreClient(StoreFile? file, bool unavailable = false)
    {
        _file = file;
        _unavailable = unavailable;
    }

    public Task<StoreFile?> GetFileAsync(Guid submissionId)
    {
        if (_unavailable)
        {
            throw new StoreUnavailableException("Store is not reachable");
        }

        return Task.FromResult(_file);
    }
}

//хранилище отчётов в памяти
public class InMemoryReportRepository : IReportRepository
{
    private readonly Dictionary<Guid, BuildReport> _reports = new Dictionary<Guid, BuildReport>();

    public void Save(BuildReport report)
    {
        _reports[report.SubmissionId] = report;
    }

    public BuildReport? GetBySubmissionId(Guid submissionId)
    {
        return _reports.GetValueOrDefault(submissionId);
    }

    public IReadOnlyList<BuildReport> GetBySubmissionIds(IReadOnlyCollection<Guid> submissionIds)
    {
        return _reports.Values.Where(r => submissionIds.Contains(r.SubmissionId)).ToList();
    }
}

public static class Zip
{
    //настоящий zip в памяти с файлами по заданным путям
    public static byte[] With(params string[] paths)
    {
        using MemoryStream stream = new MemoryStream();
        using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string path in paths)
            {
                using StreamWriter writer = new StreamWriter(zip.CreateEntry(path).Open());
                writer.Write("content");
            }
        }

        return stream.ToArray();
    }
}
