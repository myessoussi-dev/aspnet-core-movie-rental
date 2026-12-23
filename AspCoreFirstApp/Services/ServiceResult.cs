namespace AspCoreFirstApp.Services;

// Result of a write. Error is the message shown to the user.
public record ServiceResult(bool Success, string? Error = null)
{
    public static readonly ServiceResult Ok = new(true);
    public static ServiceResult Fail(string error) => new(false, error);
}
