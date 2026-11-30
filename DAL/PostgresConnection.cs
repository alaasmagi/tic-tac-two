using Base.Exception;

namespace DAL;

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
