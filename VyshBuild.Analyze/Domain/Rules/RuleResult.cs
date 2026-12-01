namespace VyshBuild.Analyze.Domain.Rules;

//результат одной проверки: прошла или нет и пояснение, попадает в details отчёта
public record RuleResult(bool Passed, string Message);
