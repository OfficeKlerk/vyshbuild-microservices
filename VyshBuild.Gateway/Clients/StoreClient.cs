using VyshBuild.Gateway.Contracts;

namespace VyshBuild.Gateway.Clients;

//http-клиент к file storing service
public class StoreClient
{
    private const string ServiceName = "File Storing Service";

    private readonly HttpClient _http;

    public StoreClient(HttpClient http)
    {
        _http = http;
    }

    //переслать сдачу в store той же формой, что прислал клиент
    public async Task<SubmissionDto> SubmitAsync(string firstName, string lastName, string assignmentId, string fileName, Stream content)
    {
        using MultipartFormDataContent form = new MultipartFormDataContent();
        form.Add(new StringContent(firstName), "firstName");
        form.Add(new StringContent(lastName), "lastName");
        form.Add(new StringContent(assignmentId), "assignmentId");
        form.Add(new StreamContent(content), "file", fileName);

        using HttpResponseMessage response = await ServiceHttp.SendAsync(ServiceName, () => _http.PostAsync("/submissions", form));
        return (await response.Content.ReadFromJsonAsync<SubmissionDto>())!;
    }

    public async Task<IReadOnlyList<SubmissionDto>> GetByAssignmentAsync(string assignmentId)
    {
        string url = $"/submissions?assignmentId={Uri.EscapeDataString(assignmentId)}";
        using HttpResponseMessage response = await ServiceHttp.SendAsync(ServiceName, () => _http.GetAsync(url));
        return (await response.Content.ReadFromJsonAsync<List<SubmissionDto>>()) ?? new List<SubmissionDto>();
    }
}
