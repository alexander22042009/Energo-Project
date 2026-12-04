namespace SchoolEnergyOptimizer.Services.Core.Models;

public record AccessToken(string Token, DateTime ExpiresAtUtc);

public record AuthenticatedUser(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);

public record LoginResult(AccessToken AccessToken, AuthenticatedUser User);

public enum LoginFailure
{
    InvalidCredentials,
    LockedOut,
    PendingApproval,
    Rejected
}

public record LoginOutcome(LoginResult? Result, LoginFailure? Failure)
{
    public bool Succeeded => Result is not null;

    public static LoginOutcome Success(LoginResult result) => new(result, null);

    public static LoginOutcome Fail(LoginFailure failure) => new(null, failure);
}

public record RegistrationRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string RequestedRole);

public record RegistrationOutcome(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static RegistrationOutcome Success() => new(true, []);

    public static RegistrationOutcome Fail(params string[] errors) => new(false, errors);
}
