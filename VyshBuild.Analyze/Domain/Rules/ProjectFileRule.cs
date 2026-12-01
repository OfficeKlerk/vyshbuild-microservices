namespace VyshBuild.Analyze.Domain.Rules;

//проверка, что в проекте есть .csproj
public class ProjectFileRule : IBuildRule
{
    public RuleResult Check(SubmissionArtifact artifact)
    {
        //без архива заглянуть внутрь нельзя
        if (artifact.Entries is null)
        {
            return new RuleResult(false, "Cannot look for .csproj: file is not a zip archive");
        }

        string? projectFile = null;
        foreach (string file in artifact.Entries)
        {
            if (file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                projectFile = file;
                break;
            }
        }

        if (projectFile is null)
        {
            return new RuleResult(false, "No project file (.csproj) found in the archive");
        }

        return new RuleResult(true, $"Found project file: {projectFile}");
    }
}
