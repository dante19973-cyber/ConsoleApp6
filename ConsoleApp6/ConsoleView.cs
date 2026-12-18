using System.Diagnostics;

namespace ProcessManager;

/// <summary>Увесь консольний ввід і вивід.</summary>
public sealed class ConsoleView
{
    private const int NameWidth = 36;
    private readonly int _refreshSeconds;

    public ConsoleView(int refreshSeconds)
    {
        _refreshSeconds = refreshSeconds;
    }

    public void ShowProcesses(IReadOnlyList<ProcessInfo> processes, int? selectedPid, string? notice)
    {
        Console.Clear();
        Console.WriteLine($"Список процесів ({DateTime.Now:HH:mm:ss}), автооновлення кожні {_refreshSeconds} с");
        Console.WriteLine(new string('-', 64));
        Console.WriteLine($"{"PID",8}  {"Process Name",-NameWidth}  {"Priority",-12}");
        Console.WriteLine(new string('-', 64));

        foreach (ProcessInfo p in processes)
        {
            string name = p.Name.Length > NameWidth ? p.Name[..(NameWidth - 3)] + "..." : p.Name;
            string mark = p.Pid == selectedPid ? " <== вибрано" : "";
            Console.WriteLine($"{p.Pid,8}  {name,-NameWidth}  {p.Priority,-12}{mark}");
        }

        Console.WriteLine(new string('-', 64));
        Console.WriteLine($"Всього процесів: {processes.Count}");

        if (notice is not null)
            Console.WriteLine(notice);
    }

    public void ShowMenu(int? selectedPid)
    {
        Console.WriteLine();
        Console.WriteLine(selectedPid is null ? "Вибраний процес: немає" : $"Вибраний процес: PID {selectedPid}");
        Console.WriteLine("[1] Вибрати за PID  [2] Запустити  [3] Змінити пріоритет  [4] Завершити  [R] Оновити  [0] Вихід");
        Console.Write("Команда: ");
    }

    /// <summary>Чекає натискання клавіші; повертає null, якщо час вийшов.</summary>
    public char? WaitForCommand(TimeSpan timeout)
    {
        DateTime end = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < end)
        {
            if (Console.KeyAvailable)
            {
                char key = Console.ReadKey(intercept: true).KeyChar;
                Console.WriteLine();
                return key;
            }
            Thread.Sleep(50);
        }
        return null;
    }

    public int? ReadPid(string prompt)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out int pid) && pid >= 0)
            return pid;

        Pause("Некоректний PID: потрібне невід'ємне ціле число.");
        return null;
    }

    public string? ReadFileName()
    {
        Console.Write("Шлях або назва програми (напр. notepad): ");
        string? file = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(file))
            return file;

        Pause("Назву програми не вказано.");
        return null;
    }

    public string ReadArguments()
    {
        Console.Write("Аргументи (необов'язково): ");
        return Console.ReadLine()?.Trim() ?? "";
    }

    public ProcessPriorityClass? ReadPriorityClass()
    {
        ProcessPriorityClass[] classes = Enum.GetValues<ProcessPriorityClass>();

        Console.WriteLine("Доступні класи пріоритету:");
        for (int i = 0; i < classes.Length; i++)
            Console.WriteLine($"  [{i + 1}] {classes[i]}");

        Console.Write("Оберіть номер: ");
        if (int.TryParse(Console.ReadLine(), out int choice) && choice >= 1 && choice <= classes.Length)
            return classes[choice - 1];

        Pause("Некоректний вибір.");
        return null;
    }

    public bool Confirm(string question)
    {
        Console.Write($"{question} [y/N]: ");
        return string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
    }

    public void Pause(string message)
    {
        Console.WriteLine(message);
        Console.WriteLine("Натисніть будь-яку клавішу...");
        Console.ReadKey(intercept: true);
    }
}
