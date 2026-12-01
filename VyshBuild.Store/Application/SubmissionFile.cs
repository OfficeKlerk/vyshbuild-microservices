namespace VyshBuild.Store.Application;

//файл сдачи для выдачи: байты и оригинальное имя
public record SubmissionFile(Stream Content, string FileName);