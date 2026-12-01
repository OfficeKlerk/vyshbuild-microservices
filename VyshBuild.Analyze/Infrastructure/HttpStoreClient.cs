using System.Net;
using System.Net.Http.Headers;
using VyshBuild.Analyze.Application;

namespace VyshBuild.Analyze.Infrastructure;

//адаптер к сервису хранения по http: переводит сетевые сбои в StoreUnavailableException
public class HttpStoreClient : IStoreClient
{
    //адрес store и таймаут уже настроены при регистрации в Program.cs
    private readonly HttpClient _http;

    public HttpStoreClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<StoreFile?> GetFileAsync(Guid submissionId)
    {
        try
        {
            using HttpResponseMessage response = await _http.GetAsync($"/submissions/{submissionId}/file");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new StoreUnavailableException($"Store returned {(int)response.StatusCode}");
            }

            byte[] content = await response.Content.ReadAsByteArrayAsync();

            //store отдаёт оригинальное имя в Content-Disposition
            ContentDispositionHeaderValue? disposition = response.Content.Headers.ContentDisposition;
            string? fileName = (disposition?.FileNameStar ?? disposition?.FileName)?.Trim('"');

            //без имени не понять расширение, правило zip честно завалит такую сдачу
            return new StoreFile(fileName ?? submissionId.ToString(), content);
        }
        catch (HttpRequestException ex)
        {
            throw new StoreUnavailableException("Store is not reachable", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new StoreUnavailableException("Store did not respond in time", ex);
        }
    }
}