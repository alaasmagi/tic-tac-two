namespace WebApp.Configuration;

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
