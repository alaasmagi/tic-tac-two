namespace WebApp.Configuration;

/// <summary>
/// Loads KEY=value lines from the nearest .env file (searching upwards from the working directory) into the
/// process environment. Variables that are already set win, so real environments override the file.
/// </summary>
public static class DotEnv
{
    public static void Load()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, ".env")))
        {
            directory = directory.Parent;
        }

        if (directory == null)
        {
            return;
        }

        foreach (var line in File.ReadAllLines(Path.Combine(directory.FullName, ".env")))
        {
            var separator = line.IndexOf('=');
            if (line.StartsWith('#') || separator <= 0)
            {
                continue;
            }

            var key = line[..separator];
            if (Environment.GetEnvironmentVariable(key) == null)
            {
                Environment.SetEnvironmentVariable(key, line[(separator + 1)..]);
            }
        }
    }
}
