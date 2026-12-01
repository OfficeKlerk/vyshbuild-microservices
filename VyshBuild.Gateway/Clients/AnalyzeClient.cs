using VyshBuild.Gateway.Contracts;

namespace VyshBuild.Gateway.Clients;

//http-клиент к file analysis service
public class AnalyzeClient
{
    private const string ServiceName = "File Analysis Service";

    private readonly HttpClient _http;

    public AnalyzeClient(HttpClient http)
    {
        _http = http;
    }

    //запустить проверку сдачи и получить отчёт
    public async Task<ReportDto> CheckAsync(Guid submissionId)
    {
        using HttpResponseMessage response = await ServiceHttp.SendAsync(ServiceName,
            () => _http.PostAsJsonAsync("/reports", new { submissionId }));
        return (await response.Content.ReadFromJsonAsync<ReportDto>())!;
    }

    //отчёты по списку сдач одним запросом, без n+1
    public async Task<IReadOnlyList<ReportDto>> GetManyAsync(IEnumerable<Guid> submissionIds)
    {
        string url = $"/reports?submissionIds={string.Join(",", submissionIds)}";
        using HttpResponseMessage response = await ServiceHttp.SendAsync(ServiceName, () => _http.GetAsync(url));
        return (await response.Content.ReadFromJsonAsync<List<ReportDto>>()) ?? new List<ReportDto>();
    }
}
