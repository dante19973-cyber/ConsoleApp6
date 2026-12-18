namespace ProcessManager;

/// <summary>Дані про процес, які відображаються у списку.</summary>
public sealed record ProcessInfo(int Pid, string Name, string Priority);
