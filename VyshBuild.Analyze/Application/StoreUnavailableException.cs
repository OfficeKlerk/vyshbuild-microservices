namespace VyshBuild.Analyze.Application;

//store не ответил или упал — проверку выполнить нельзя
public class StoreUnavailableException : Exception
{
    //inner может не быть: например, store ответил 500, но исключения не было
    public StoreUnavailableException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
