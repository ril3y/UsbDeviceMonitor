using System.Windows.Threading;
using WpfApplication = System.Windows.Application;

namespace UsbDeviceMonitor.Wpf.Services;

/// <summary>
/// WPF implementation of <see cref="IDispatcher"/>.
/// </summary>
public sealed class WpfDispatcher : IDispatcher
{
    private readonly Dispatcher _dispatcher;

    /// <summary>
    /// Initializes a new instance using the application dispatcher.
    /// </summary>
    public WpfDispatcher()
    {
        _dispatcher = WpfApplication.Current?.Dispatcher
                      ?? Dispatcher.CurrentDispatcher;
    }

    /// <inheritdoc />
    public void Invoke(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _dispatcher.Invoke(action);
        }
    }

    /// <inheritdoc />
    public async Task InvokeAsync(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            await _dispatcher.InvokeAsync(action);
        }
    }

    /// <inheritdoc />
    public async Task<T> InvokeAsync<T>(Func<T> func)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (_dispatcher.CheckAccess())
        {
            return func();
        }

        return await _dispatcher.InvokeAsync(func);
    }
}
