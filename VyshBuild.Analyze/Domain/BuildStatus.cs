namespace VyshBuild.Analyze.Domain;

//итог проверки сдачи
public enum BuildStatus
{
    Success,   //все правила выполнены
    Failed,    //проверка прошла, но правила не выполнены
    Error      //проверку не удалось выполнить
}
