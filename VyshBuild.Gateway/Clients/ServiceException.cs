namespace VyshBuild.Gateway.Clients;

//ошибка внутреннего сервиса с кодом, который gateway отдаст клиенту:
//503 — сервис недоступен (сеть, таймаут, 5xx), 4xx — сервис отклонил запрос, пересылаем как есть
public class ServiceException : Exception
{
    public ServiceException(int statusCode, string message, Exception? inner = null) : base(message, inner)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }

    public bool IsUnavailable => StatusCode == StatusCodes.Status503ServiceUnavailable;
}
