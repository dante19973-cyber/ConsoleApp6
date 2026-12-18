namespace ProcessManager;

/// <summary>Помилка операції над процесом з готовим для користувача повідомленням.</summary>
public sealed class ProcessOperationException : Exception
{
    public ProcessOperationException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
