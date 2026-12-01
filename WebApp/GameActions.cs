using Base.Authorization;

namespace WebApp;

/// <summary>Permission actions beyond Base's standard ones, from the auth contract.</summary>
public class GameActions : Actions
{
    public const string Play = "play";
}
