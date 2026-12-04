using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AIMonitor.Application.Windows;

namespace AIMonitor.Infrastructure.Windows;

/// <summary>
/// Detects the Microsoft Store (MSIX) channel at run time (R-030, S1): the process has package identity when
/// <c>GetCurrentPackageFullName</c> answers success or "buffer too small"; APPMODEL_ERROR_NO_PACKAGE (15700) means
/// an unpackaged copy. Computed once.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class PackageAppChannel : IAppChannel
{
    private const int ErrorSuccess = 0;
    private const int ErrorInsufficientBuffer = 122;

    public PackageAppChannel(Func<int>? packageNameStatus = null, Func<bool>? startupActivation = null)
    {
        IsStorePackage = IsPackaged((packageNameStatus ?? QueryPackageNameStatus)());
        LaunchedByStartupTask = IsStorePackage && ReadStartupActivation(startupActivation ?? DefaultStartupActivation);
    }

    public bool IsStorePackage { get; }

    public bool LaunchedByStartupTask { get; }

    private static bool IsPackaged(int status) => status is ErrorSuccess or ErrorInsufficientBuffer;

    private static bool ReadStartupActivation(Func<bool> read)
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static int QueryPackageNameStatus()
    {
        var length = 0;
        return GetCurrentPackageFullName(ref length, null);
    }

    private static bool DefaultStartupActivation() =>
        global::Windows.ApplicationModel.AppInstance.GetActivatedEventArgs()?.Kind
            == global::Windows.ApplicationModel.Activation.ActivationKind.StartupTask;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, char[]? packageFullName);
}
