namespace Domain;

/// <summary>Error codes for expected game failures that Base.DTO's ErrorDefaults has no code for.</summary>
public static class GameErrorCodes
{
    public const string NotYourTurn = "NOT_YOUR_TURN";
    public const string IllegalMove = "ILLEGAL_MOVE";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string InvalidOperation = "INVALID_OPERATION";
}
