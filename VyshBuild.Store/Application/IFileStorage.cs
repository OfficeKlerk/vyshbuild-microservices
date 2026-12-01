namespace VyshBuild.Store.Application;

//интерфейс для хранилища файлов
public interface IFileStorage
{
    //сохранение файла(поток байт) по id сдачи
    void Save(Guid id, Stream file);
    
    //получить файл по id сдачи, null если файла нет
    Stream? Load(Guid id);
}
