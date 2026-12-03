namespace Daylog.Core;

public static class LogPaths
{
    public static string Resolve()
    {
        var configured = Environment.GetEnvironmentVariable("DAYLOG_FILE");
        if (!string.IsNullOrWhiteSpace(configured))
            return Path.GetFullPath(configured);

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".daylog", "entries.json");
    }
}
