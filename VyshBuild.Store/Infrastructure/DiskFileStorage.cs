using VyshBuild.Store.Application;

namespace VyshBuild.Store.Infrastructure;

//хранение файлов сдач на диске, имя файла = id сдачи.
public class DiskFileStorage : IFileStorage
{
    private readonly string _dirPath;

    public DiskFileStorage(string dirPath)
    {
        _dirPath = dirPath;
        Directory.CreateDirectory(dirPath);
    }
    
    
    public void Save(Guid id, Stream file)
    {
        using FileStream target = File.Create(Path.Combine(_dirPath, id.ToString()));
        file.CopyTo(target);
    }

    public Stream? Load(Guid id)
    {
        string path = Path.Combine(_dirPath, id.ToString());

        if (!File.Exists(path))
        {
            return null;   
        }

        return File.OpenRead(path);   
    }
}