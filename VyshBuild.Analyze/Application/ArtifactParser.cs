using System.IO.Compression;
using VyshBuild.Analyze.Domain.Rules;

namespace VyshBuild.Analyze.Application;

//разбор файла сдачи в артефакт для правил: имя, размер и список файлов в архиве
public static class ArtifactParser
{
    public static SubmissionArtifact Parse(StoreFile file)
    {
        //размер
        long size = file.Content.Length;

        //пытаемся прочитать оглавление архива
        IReadOnlyList<string>? entries;
        try
        {
            using MemoryStream stream = new MemoryStream(file.Content);   //byte[] -> Stream
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);

            entries = zip.Entries
                .Where(e => e.Name != "")      //папки ("Lab3/") тоже в оглавлении, у них пустое Name — берём только файлы
                .Select(e => e.FullName)       //путь внутри архива: "Lab3/Program.cs"
                .ToList();
        }
        catch (InvalidDataException)
        {
            entries = null;                    //байты не в формате zip
        }

        //собираем артефакт
        return new SubmissionArtifact(file.FileName, size, entries);
    }
}
