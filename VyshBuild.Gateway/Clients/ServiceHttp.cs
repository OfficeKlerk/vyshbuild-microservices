using System.Text.Json;

namespace VyshBuild.Gateway.Clients;

//отправка запроса во внутренний сервис с единым переводом сбоев для store и analyze
public static class ServiceHttp
{
    public static async Task<HttpResponseMessage> SendAsync(string serviceName, Func<Task<HttpResponseMessage>> send)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (HttpRequestException ex)
        {
            throw new ServiceException(503, $"{serviceName} is unavailable: not reachable", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new ServiceException(503, $"{serviceName} is unavailable: did not respond in time", ex);
        }

        if ((int)response.StatusCode >= 500)
        {
            response.Dispose();
            throw new ServiceException(503, $"{serviceName} is unavailable: returned {(int)response.StatusCode}");
        }

        if (!response.IsSuccessStatusCode)
        {
            int code = (int)response.StatusCode;
            string error = await ReadErrorAsync(response);
            response.Dispose();
            throw new ServiceException(code, error);
        }

        return response;
    }

    //сервисы пишут ошибки как { "error": "..." }
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync();
        try
        {
            using JsonDocument json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("error", out JsonElement error) && error.GetString() is string text)
            {
                return text;
            }
        }
        catch (JsonException)
        {
        }

        return $"Request rejected with {(int)response.StatusCode}";
    }
}
