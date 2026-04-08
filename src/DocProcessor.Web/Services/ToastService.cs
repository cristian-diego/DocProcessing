namespace DocProcessor.Web.Services;

public enum ToastType
{
    Success,
    Info,
    Warning,
    Error
}

public sealed record ToastMessage(string Title, string Message, ToastType Type, DateTime CreatedAt)
{
    public Guid Id { get; } = Guid.NewGuid();
}

public sealed class ToastService
{
    private readonly List<ToastMessage> _toasts = [];
    private readonly object _lock = new();

    public event Action? OnChange;

    public IReadOnlyList<ToastMessage> Toasts
    {
        get
        {
            lock (_lock)
            {
                return _toasts.ToList();
            }
        }
    }

    public void ShowSuccess(string title, string message)
    {
        AddToast(title, message, ToastType.Success);
    }

    public void ShowInfo(string title, string message)
    {
        AddToast(title, message, ToastType.Info);
    }

    public void ShowWarning(string title, string message)
    {
        AddToast(title, message, ToastType.Warning);
    }

    public void ShowError(string title, string message)
    {
        AddToast(title, message, ToastType.Error);
    }

    public void Remove(Guid toastId)
    {
        lock (_lock)
        {
            _toasts.RemoveAll(t => t.Id == toastId);
        }

        OnChange?.Invoke();
    }

    private void AddToast(string title, string message, ToastType type)
    {
        var toast = new ToastMessage(title, message, type, DateTime.UtcNow);

        lock (_lock)
        {
            _toasts.Add(toast);
        }

        OnChange?.Invoke();

        // Auto-dismiss after 5 seconds
        _ = Task.Delay(TimeSpan.FromSeconds(5)).ContinueWith(_ => Remove(toast.Id));
    }
}
