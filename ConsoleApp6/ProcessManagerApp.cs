namespace ProcessManager;

/// <summary>Головний цикл програми та обробка команд меню.</summary>
public sealed class ProcessManagerApp
{
    private const int RefreshSeconds = 10;

    private readonly ProcessService _service = new();
    private readonly ConsoleView _view = new(RefreshSeconds);
    private int? _selectedPid;

    public void Run()
    {
        while (true)
        {
            IReadOnlyList<ProcessInfo> processes = _service.GetProcesses();
            string? notice = ValidateSelection(processes);

            _view.ShowProcesses(processes, _selectedPid, notice);
            _view.ShowMenu(_selectedPid);

            char? command = _view.WaitForCommand(TimeSpan.FromSeconds(RefreshSeconds));
            if (command is null)
                continue; // минуло 10 секунд без дій — оновлюємо список

            if (command == '0')
                return;

            try
            {
                Execute(command.Value);
            }
            catch (ProcessOperationException ex)
            {
                _view.Pause(ex.Message);
            }
        }
    }

    private void Execute(char command)
    {
        switch (command)
        {
            case '1': SelectProcess(); break;
            case '2': StartProcess(); break;
            case '3': ChangePriority(); break;
            case '4': KillProcess(); break;
            case 'r': case 'R': break;
            default: _view.Pause("Невідома команда."); break;
        }
    }

    /// <summary>Скидає вибір, якщо вибраний процес зник зі списку.</summary>
    private string? ValidateSelection(IReadOnlyList<ProcessInfo> processes)
    {
        if (_selectedPid is null || processes.Any(p => p.Pid == _selectedPid))
            return null;

        string message = $"Вибраний процес {_selectedPid} вже завершився — вибір скинуто.";
        _selectedPid = null;
        return message;
    }

    private void SelectProcess()
    {
        int? pid = _view.ReadPid("Введіть PID: ");
        if (pid is null) return;

        ProcessInfo info = _service.GetInfo(pid.Value);
        _selectedPid = info.Pid;
        _view.Pause($"Вибрано: PID {info.Pid}, {info.Name}, пріоритет: {info.Priority}");
    }

    private void StartProcess()
    {
        string? file = _view.ReadFileName();
        if (file is null) return;

        string args = _view.ReadArguments();
        int? pid = _service.Start(file, args);

        _view.Pause(pid is null
            ? "Команду виконано (новий процес не створено — можливо, використано вже запущений)."
            : $"Процес запущено. PID: {pid}");
    }

    private void ChangePriority()
    {
        int? pid = GetTargetPid();
        if (pid is null) return;

        var priority = _view.ReadPriorityClass();
        if (priority is null) return;

        var result = _service.SetPriority(pid.Value, priority.Value);
        _view.Pause($"Пріоритет змінено на {result}.");
    }

    private void KillProcess()
    {
        int? pid = GetTargetPid();
        if (pid is null) return;

        ProcessInfo info = _service.GetInfo(pid.Value);
        if (!_view.Confirm($"Завершити {info.Name} (PID {info.Pid})?"))
        {
            _view.Pause("Скасовано.");
            return;
        }

        bool exited = _service.Kill(pid.Value);
        if (exited) _selectedPid = null;

        _view.Pause(exited ? "Процес завершено." : "Сигнал надіслано, але процес ще не завершився.");
    }

    /// <summary>Повертає вибраний PID, а якщо процес не вибрано — запитує його.</summary>
    private int? GetTargetPid() =>
        _selectedPid ?? _view.ReadPid("Процес не вибрано. Введіть PID: ");
}
