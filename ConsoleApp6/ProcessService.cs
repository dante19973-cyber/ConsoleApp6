using System.ComponentModel;
using System.Diagnostics;

namespace ProcessManager;

/// <summary>Уся робота з System.Diagnostics.Process (без введення/виведення в консоль).</summary>
public sealed class ProcessService
{
    public const string UnknownPriority = "N/A";

    /// <summary>Повертає всі доступні процеси, відсортовані за PID.</summary>
    public IReadOnlyList<ProcessInfo> GetProcesses()
    {
        var result = new List<ProcessInfo>();

        foreach (Process p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    result.Add(new ProcessInfo(p.Id, p.ProcessName, GetPriority(p)));
                }
                catch (InvalidOperationException)
                {
                    // процес завершився, поки ми формували список — пропускаємо
                }
            }
        }

        return result.OrderBy(p => p.Pid).ToList();
    }

    /// <summary>Повертає інформацію про процес за PID.</summary>
    public ProcessInfo GetInfo(int pid)
    {
        using Process p = GetById(pid);
        try
        {
            return new ProcessInfo(p.Id, p.ProcessName, GetPriority(p));
        }
        catch (InvalidOperationException ex)
        {
            throw new ProcessOperationException($"Процес із PID {pid} уже завершився.", ex);
        }
    }

    /// <summary>Запускає новий процес і повертає його PID (або null, якщо новий процес не створено).</summary>
    public int? Start(string fileName, string arguments)
    {
        try
        {
            using Process? p = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = true
            });

            return p?.Id;
        }
        catch (Win32Exception ex)
        {
            throw new ProcessOperationException($"Не вдалося запустити процес: {ex.Message}", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ProcessOperationException($"Некоректні параметри запуску: {ex.Message}", ex);
        }
    }

    /// <summary>Змінює клас пріоритету й повертає встановлене значення.</summary>
    public ProcessPriorityClass SetPriority(int pid, ProcessPriorityClass priority)
    {
        using Process p = GetById(pid);
        try
        {
            p.PriorityClass = priority;
            p.Refresh();
            return p.PriorityClass;
        }
        catch (Win32Exception ex)
        {
            throw new ProcessOperationException(
                "Відмова в доступі. Запустіть програму від імені адміністратора " +
                "(RealTime та системні процеси потребують прав).", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ProcessOperationException("Процес уже завершився.", ex);
        }
        catch (PlatformNotSupportedException ex)
        {
            throw new ProcessOperationException($"Операція не підтримується на цій платформі: {ex.Message}", ex);
        }
    }

    /// <summary>Примусово завершує процес. Повертає true, якщо він завершився протягом 3 секунд.</summary>
    public bool Kill(int pid)
    {
        using Process p = GetById(pid);
        try
        {
            p.Kill();
            return p.WaitForExit(3000);
        }
        catch (Win32Exception ex)
        {
            throw new ProcessOperationException(
                "Відмова в доступі або процес уже завершується. " +
                "Спробуйте запустити програму від імені адміністратора.", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ProcessOperationException("Процес уже завершився.", ex);
        }
        catch (NotSupportedException ex)
        {
            throw new ProcessOperationException($"Операція не підтримується: {ex.Message}", ex);
        }
    }

    private static Process GetById(int pid)
    {
        try
        {
            return Process.GetProcessById(pid);
        }
        catch (ArgumentException ex)
        {
            throw new ProcessOperationException($"Процес із PID {pid} не знайдено (можливо, вже завершився).", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ProcessOperationException($"Процес із PID {pid} недоступний.", ex);
        }
    }

    private static string GetPriority(Process p)
    {
        try
        {
            return p.PriorityClass.ToString();
        }
        catch (Win32Exception) { return UnknownPriority; }              // немає доступу
        catch (InvalidOperationException) { return UnknownPriority; }   // процес завершився
        catch (NotSupportedException) { return UnknownPriority; }       // не підтримується
    }
}
