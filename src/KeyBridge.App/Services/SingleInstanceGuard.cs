namespace KeyBridge.App.Services;

/// <summary>
/// Prevents multiple KeyBridge instances and signals the running instance to show Settings if launched again.
/// </summary>
internal sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\KeyBridge_SingleInstance_Mutex";
    private const string ActivationEventName = @"Local\KeyBridge_ShowSettings_Event";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activationEvent;
    private RegisteredWaitHandle? _registeredWait;

    public bool IsPrimaryInstance { get; }

    public SingleInstanceGuard()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        IsPrimaryInstance = createdNew;
        _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);
    }

    public void ListenForSecondaryLaunches(Action onSecondaryLaunch)
    {
        if (!IsPrimaryInstance)
        {
            return;
        }

        _registeredWait = ThreadPool.RegisterWaitForSingleObject(
            _activationEvent,
            (_, _) => onSecondaryLaunch(),
            state: null,
            millisecondsTimeOutInterval: -1,
            executeOnlyOnce: false);
    }

    public void SignalPrimaryInstance()
    {
        try
        {
            _activationEvent.Set();
        }
        catch
        {
            // Best-effort signal.
        }
    }

    public void Dispose()
    {
        _registeredWait?.Unregister(null);
        _activationEvent.Dispose();
        if (IsPrimaryInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch
            {
                // Ignore if already released.
            }
        }
        _mutex.Dispose();
    }
}
