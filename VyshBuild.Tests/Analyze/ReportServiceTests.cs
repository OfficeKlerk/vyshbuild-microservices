using VyshBuild.Analyze.Application;
using VyshBuild.Analyze.Domain;
using VyshBuild.Analyze.Domain.Rules;

namespace VyshBuild.Tests.Analyze;

public class ReportServiceTests
{
    private static readonly IBuildRule[] Rules =
    {
        new NotEmptyRule(), new ZipArchiveRule(), new ProjectFileRule(), new EntryPointRule()
    };

    private static ReportService Service(IStoreClient store, IReportRepository? reports = null)
    {
        return new ReportService(store, reports ?? new InMemoryReportRepository(), Rules);
    }

    [Fact]
    public async Task ProjectWithCsprojAndProgram_IsSuccess()
    {
        StoreFile file = new StoreFile("hw1.zip", Zip.With("Lab/Lab.csproj", "Lab/Program.cs"));

        BuildReport? report = await Service(new FakeStoreClient(file)).CheckAsync(Guid.NewGuid());

        Assert.Equal(BuildStatus.Success, report!.Status);
        Assert.True(report.IsSuccess);
        Assert.Equal(4, report.Details.Count);
    }

    [Fact]
    public async Task EmptyFile_StopsAtFirstRule()
    {
        BuildReport? report = await Service(new FakeStoreClient(new StoreFile("hw1.zip", Array.Empty<byte>()))).CheckAsync(Guid.NewGuid());

        Assert.Equal(BuildStatus.Failed, report!.Status);
        Assert.Single(report.Details);
    }

    [Fact]
    public async Task NotZip_IsFailedWithReason()
    {
        BuildReport? report = await Service(new FakeStoreClient(new StoreFile("hw1.pdf", new byte[] { 1, 2, 3 }))).CheckAsync(Guid.NewGuid());

        Assert.Equal(BuildStatus.Failed, report!.Status);
        Assert.Contains("Expected a .zip archive", report.Details.Last());
    }

    [Fact]
    public async Task ZipWithOnlyReadme_HasNoProjectFile()
    {
        BuildReport? report = await Service(new FakeStoreClient(new StoreFile("hw1.zip", Zip.With("README.md")))).CheckAsync(Guid.NewGuid());

        Assert.Equal(BuildStatus.Failed, report!.Status);
        Assert.Contains(".csproj", report.Details.Last());
    }

    [Fact]
    public async Task MyProgramCs_IsNotEntryPoint()
    {
        StoreFile file = new StoreFile("hw1.zip", Zip.With("Lab/Lab.csproj", "Lab/MyProgram.cs"));

        BuildReport? report = await Service(new FakeStoreClient(file)).CheckAsync(Guid.NewGuid());

        Assert.Equal(BuildStatus.Failed, report!.Status);
    }

    [Fact]
    public async Task UnknownSubmission_ReturnsNullAndSavesNothing()
    {
        InMemoryReportRepository reports = new InMemoryReportRepository();
        Guid id = Guid.NewGuid();

        BuildReport? report = await Service(new FakeStoreClient(null), reports).CheckAsync(id);

        Assert.Null(report);
        Assert.Null(reports.GetBySubmissionId(id));
    }

    [Fact]
    public async Task StoreUnavailable_GivesErrorReport()
    {
        BuildReport? report = await Service(new FakeStoreClient(null, unavailable: true)).CheckAsync(Guid.NewGuid());

        Assert.Equal(BuildStatus.Error, report!.Status);
        Assert.Contains("Store unavailable", report.Details.Single());
    }

    [Fact]
    public async Task StoreUnavailable_DoesNotOverwritePreviousReport()
    {
        InMemoryReportRepository reports = new InMemoryReportRepository();
        Guid id = Guid.NewGuid();
        await Service(new FakeStoreClient(new StoreFile("hw1.pdf", new byte[] { 1 })), reports).CheckAsync(id);

        BuildReport? recheck = await Service(new FakeStoreClient(null, unavailable: true), reports).CheckAsync(id);

        Assert.Equal(BuildStatus.Error, recheck!.Status);
        Assert.Equal(BuildStatus.Failed, reports.GetBySubmissionId(id)!.Status);
    }
}
