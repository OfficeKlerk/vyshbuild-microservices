namespace VyshBuild.Analyze.Domain.Rules;

//правило: файл - читаемый zip-архив, остальные правила смотрят внутрь архива
public class ZipArchiveRule : IBuildRule
{
    public RuleResult Check(SubmissionArtifact artifact)
    {
        if (!artifact.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return new RuleResult(false, $"Expected a .zip archive, got {artifact.FileName}");
        }

        //проверяем, что архив реально открылся
        if (artifact.Entries is null)
        {
            return new RuleResult(false, $"File {artifact.FileName} is not a valid zip archive");
        }

        return new RuleResult(true, $"Valid zip archive ({artifact.Entries.Count} entries)");
    }
}
