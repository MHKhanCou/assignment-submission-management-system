using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using AssignmentSystem.Api.Services;

namespace AssignmentSystem.Tests;

public class AuthServiceTests
{
    private static AuthService BuildAuthService(TestScenario s)
    {
        var jwt = new JwtOptions
        {
            Key = "test-signing-key-that-is-long-enough-for-hmac-sha256",
            Issuer = "AssignmentSystem.Api",
            Audience = "AssignmentSystem.Frontend",
            ExpiryMinutes = 60
        };

        return new AuthService(s.Db, new TokenService(jwt, s.Clock));
    }

    [Fact]
    public async Task Login_with_correct_credentials_returns_a_token_and_the_users_role()
    {
        using var s = new TestScenario();
        var auth = BuildAuthService(s);

        var result = await auth.LoginAsync(new LoginRequest("teacher1@test.edu", "Password@123"));

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal(UserRole.Teacher, result.User.Role);
        Assert.Equal(s.Clock.UtcNow.AddMinutes(60), result.ExpiresAtUtc);
    }

    [Fact]
    public async Task Login_is_case_insensitive_on_the_email()
    {
        using var s = new TestScenario();
        var auth = BuildAuthService(s);

        var result = await auth.LoginAsync(new LoginRequest("  TEACHER1@Test.edu ", "Password@123"));

        Assert.Equal(UserRole.Teacher, result.User.Role);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_rejected()
    {
        using var s = new TestScenario();
        var auth = BuildAuthService(s);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => auth.LoginAsync(new LoginRequest("teacher1@test.edu", "WrongPassword")));
    }

    [Fact]
    public async Task Login_with_an_unknown_email_fails_the_same_way_as_a_wrong_password()
    {
        using var s = new TestScenario();
        var auth = BuildAuthService(s);

        // Identical exception type and message, so the endpoint cannot enumerate accounts.
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(
            () => auth.LoginAsync(new LoginRequest("nobody@test.edu", "Password@123")));
        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(
            () => auth.LoginAsync(new LoginRequest("teacher1@test.edu", "WrongPassword")));

        Assert.Equal(wrongPassword.Message, unknown.Message);
    }

    [Fact]
    public async Task Deactivated_accounts_cannot_log_in()
    {
        using var s = new TestScenario();
        var auth = BuildAuthService(s);

        s.Teacher.IsActive = false;
        await s.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => auth.LoginAsync(new LoginRequest("teacher1@test.edu", "Password@123")));
    }

    [Fact]
    public void Passwords_are_never_stored_in_plain_text()
    {
        using var s = new TestScenario();

        Assert.DoesNotContain("Password@123", s.Teacher.PasswordHash);
        Assert.StartsWith("$2", s.Teacher.PasswordHash);
    }
}
