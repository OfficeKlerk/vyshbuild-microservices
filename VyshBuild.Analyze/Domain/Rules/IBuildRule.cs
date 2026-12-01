namespace VyshBuild.Analyze.Domain.Rules;

//правило для проверки во время составления отчёта
public interface IBuildRule
{
    //проверить артефакт, вернуть итог и пояснение
    RuleResult Check(SubmissionArtifact artifact);
}
