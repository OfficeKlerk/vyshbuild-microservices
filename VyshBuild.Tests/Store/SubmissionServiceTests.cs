using VyshBuild.Store.Application;
using VyshBuild.Store.Domain;
using VyshBuild.Store.Infrastructure;

namespace VyshBuild.Tests.Store;

//сервис на настоящих json и диске во временной папке
public class SubmissionServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "vyshbuild-tests-" + Guid.NewGuid());
    private readonly SubmissionService _service;

    public SubmissionServiceTests()
    {
        _service = new SubmissionService(
            new JsonSubmissionRepository(Path.Combine(_dir, "submissions.json")),
            new DiskFileStorage(Path.Combine(_dir, "files")));
    }

    public void Dispose()
    {
        Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Submit_SavesRecordAndFile()
    {
        Submission submission = _service.Submit("Ivan", "Ivanov", "hw1", "hw1.zip", new MemoryStream(new byte[] { 1, 2, 3 }));

        Assert.Equal("hw1", _service.GetById(submission.Id)!.AssignmentId);
        SubmissionFile file = _service.GetFile(submission.Id)!;
        using MemoryStream copy = new MemoryStream();
        file.Content.CopyTo(copy);
        file.Content.Dispose();
        Assert.Equal(new byte[] { 1, 2, 3 }, copy.ToArray());
        Assert.Equal("hw1.zip", file.FileName);
    }

    [Fact]
    public void EmptyFile_IsAccepted_BecauseCheckingIsAnalyzeJob()
    {
        Submission submission = _service.Submit("Ivan", "Ivanov", "hw1", "hw1.zip", new MemoryStream());

        Assert.NotNull(_service.GetById(submission.Id));
    }

    [Fact]
    public void EmptyLastName_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => _service.Submit("Ivan", " ", "hw1", "hw1.zip", new MemoryStream()));
    }

    [Fact]
    public void GetByAssignment_ReturnsOnlyThatAssignment()
    {
        _service.Submit("Ivan", "Ivanov", "hw1", "a.zip", new MemoryStream());
        _service.Submit("Petr", "Petrov", "hw2", "b.zip", new MemoryStream());

        IReadOnlyList<Submission> hw1 = _service.GetByAssignment("hw1");

        Assert.Equal("Ivanov", hw1.Single().LastName);
    }
}
