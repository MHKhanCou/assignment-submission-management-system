using AssignmentSystem.Api.Domain;

namespace AssignmentSystem.Api.Dtos;

public record LoginRequest(string Email, string Password);

public record LoginResponse(
    string Token,
    DateTime ExpiresAtUtc,
    UserDto User);

public record UserDto(
    Guid Id,
    string FullName,
    string Email,
    UserRole Role,
    bool IsActive,
    DateTime CreatedAt);

public record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    UserRole Role);

public record UpdateUserRequest(
    string FullName,
    bool IsActive,
    string? Password);
