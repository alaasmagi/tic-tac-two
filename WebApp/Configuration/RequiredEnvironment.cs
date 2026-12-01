using Base.Exception;

namespace WebApp.Configuration;

/// <summary>Reads configuration that must come from the environment (.env); a missing value stops startup.</summary>
public static class RequiredEnvironment
{
    public static string Get(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrEmpty(value))
        {
            throw new BaseException("CONFIGURATION_MISSING", $"Environment variable {name} is not set");
        }

        return value;
    }
}
