namespace SchoolEnergyOptimizer.Services.Core.Models;

public record AccessToken(string Token, DateTime ExpiresAtUtc);

public record AuthenticatedUser(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);

public record LoginResult(AccessToken AccessToken, AuthenticatedUser User);

public enum LoginFailure
{
    InvalidCredentials,
    LockedOut
}

public record LoginOutcome(LoginResult? Result, LoginFailure? Failure)
{
    public bool Succeeded => Result is not null;

    public static LoginOutcome Success(LoginResult result) => new(result, null);

    public static LoginOutcome Fail(LoginFailure failure) => new(null, failure);
}
