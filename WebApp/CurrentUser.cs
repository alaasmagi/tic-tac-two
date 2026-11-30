namespace WebApp;

/// <summary>
/// TODO(keycloak): the signed-in user lives in the session until Keycloak login replaces it.
/// Remove this class and read the user id from the token's sub claim instead.
/// </summary>
public static class CurrentUser
{
    private const string UserIdKey = "UserId";
    private const string UsernameKey = "Username";

    public static void SignIn(ISession session, Guid userId, string displayName)
    {
        session.SetString(UserIdKey, userId.ToString());
        session.SetString(UsernameKey, displayName);
    }

    public static Guid? GetUserId(ISession session) =>
        Guid.TryParse(session.GetString(UserIdKey), out var userId) ? userId : null;

    public static string GetUsername(ISession session) => session.GetString(UsernameKey) ?? string.Empty;
}
