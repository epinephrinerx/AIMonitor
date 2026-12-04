namespace AIMonitor.Application.Windows;

/// <summary>
/// Which distribution channel this copy runs in (R-030). One executable serves both: the Microsoft Store (MSIX)
/// copy is detected at run time, everything else is the Inno Setup or portable copy.
/// </summary>
public interface IAppChannel
{
    /// <summary>True when the process runs with package identity (installed from the Microsoft Store package).</summary>
    bool IsStorePackage { get; }

    /// <summary>True when Windows started this packaged copy through its start-up task at sign-in.</summary>
    bool LaunchedByStartupTask { get; }
}
