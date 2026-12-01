namespace VyshBuild.Analyze.Application;

//файл сдачи, полученный из store: оригинальное имя и байты
public record StoreFile(string FileName, byte[] Content);
