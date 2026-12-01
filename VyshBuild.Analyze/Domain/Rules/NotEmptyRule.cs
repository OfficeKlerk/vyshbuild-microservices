namespace VyshBuild.Analyze.Domain.Rules;

//правило: файл не пустой
public class NotEmptyRule : IBuildRule
{
    public RuleResult Check(SubmissionArtifact artifact)
    {
        if (artifact.Size <= 0)
        {
            return new RuleResult(false, "File is empty (0 bytes)");
        }

        return new RuleResult(true, $"File is not empty ({artifact.Size} bytes)");
    }
}
