namespace VyshBuild.Analyze.Domain.Rules;

//проверка, что в проекте есть входная точка
public class EntryPointRule : IBuildRule
{
    public RuleResult Check(SubmissionArtifact artifact)
    {
        //без архива заглянуть внутрь нельзя
        if (artifact.Entries is null)
        {
            return new RuleResult(false, "Cannot look for Program.cs: file is not a zip archive");
        }

        string? entryPoint = null;
        foreach (string file in artifact.Entries)
        {
            //сравниваем имя целиком, чтобы MyProgram.cs не прошёл
            if (string.Equals(Path.GetFileName(file), "Program.cs", StringComparison.OrdinalIgnoreCase))
            {
                entryPoint = file;
                break;
            }
        }

        if (entryPoint is null)
        {
            return new RuleResult(false, "No entry point (Program.cs) found in the archive");
        }

        return new RuleResult(true, $"Found entry point: {entryPoint}");
    }
}
