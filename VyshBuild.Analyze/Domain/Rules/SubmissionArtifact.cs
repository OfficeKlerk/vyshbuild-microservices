namespace VyshBuild.Analyze.Domain.Rules;

//сдача, разобранная один раз для всех правил; Entries — пути файлов в архиве, null если не zip или архив битый
public record SubmissionArtifact(string FileName, long Size, IReadOnlyList<string>? Entries);
