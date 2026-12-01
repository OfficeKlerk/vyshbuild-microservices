namespace VyshBuild.Analyze.Application;

//порт к сервису хранения
public interface IStoreClient
{
    //файл сдачи с оригинальным именем; null если сдачи нет, StoreUnavailableException если store недоступен
    Task<StoreFile?> GetFileAsync(Guid submissionId);
}
