using Base.Exception;

namespace DAL;

/// <summary>Reads the Postgres connection string from the DATABASE_CONNECTION_STRING environment variable (see .env).</summary>
public static class PostgresConnection
{
    private const string VariableName = "DATABASE_CONNECTION_STRING";

    public static string FromEnvironment()
    {
        var connectionString = Environment.GetEnvironmentVariable(VariableName);
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new BaseException("CONFIGURATION_MISSING", $"Environment variable {VariableName} is not set");
        }

        return connectionString;
    }
}
