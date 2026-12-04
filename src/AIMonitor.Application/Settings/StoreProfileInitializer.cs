namespace AIMonitor.Application.Settings;

/// <summary>
/// First launch of the Microsoft Store copy (R-030): a fresh profile with default settings, written once.
/// Never reads the legacy registry (the migration belongs to the Inno copy).
/// </summary>
public static class StoreProfileInitializer
{
    /// <returns>True when the profile was created now (first launch); false when settings already existed.</returns>
    public static async Task<bool> InitializeAsync(ISettingsStore store, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (store.Exists)
        {
            return false;
        }

        await store.SaveAsync(new AppSettings(), ct).ConfigureAwait(false);
        return true;
    }
}
