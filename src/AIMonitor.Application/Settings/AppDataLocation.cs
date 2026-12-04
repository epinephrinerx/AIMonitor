namespace AIMonitor.Application.Settings;

/// <summary>
/// Where each channel keeps its data (R-030). The Store copy uses its own folder so Windows' AppData redirection
/// for packaged apps never reads or modifies the Inno copy's files, and it starts from a fresh profile.
/// </summary>
public static class AppDataLocation
{
    public const string InnoFolderName = "AIUsageMonitor";
    public const string StoreFolderName = "AIUsageMonitor.Store";

    public static string FolderName(bool isStorePackage) => isStorePackage ? StoreFolderName : InnoFolderName;

    /// <summary>The read-only legacy registry migration (ADR-0002) belongs to the Inno copy only.</summary>
    public static bool RunsLegacyMigration(bool isStorePackage) => !isStorePackage;
}
