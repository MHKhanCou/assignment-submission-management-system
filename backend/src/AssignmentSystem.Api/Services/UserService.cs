using AssignmentSystem.Api.Common;
using AssignmentSystem.Api.Data;
using AssignmentSystem.Api.Domain;
using AssignmentSystem.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AssignmentSystem.Api.Services;

public interface IUserService
{
    Task<PagedResult<UserDto>> ListAsync(Caller caller, UserRole? role, string? search, PageQuery paging, CancellationToken ct = default);
    Task<UserDto> GetAsync(Caller caller, Guid id, CancellationToken ct = default);
    Task<UserDto> CreateAsync(Caller caller, CreateUserRequest request, CancellationToken ct = default);
    Task<UserDto> UpdateAsync(Caller caller, Guid id, UpdateUserRequest request, CancellationToken ct = default);
    Task DeleteAsync(Caller caller, Guid id, CancellationToken ct = default);
}

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db) => _db = db;

    private static void RequireAdmin(Caller caller)
    {
        if (!caller.IsAdmin)
            throw new ForbiddenException("Only administrators can manage users.");
    }

    public async Task<PagedResult<UserDto>> ListAsync(Caller caller, UserRole? role, string? search, PageQuery paging, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var (page, size) = paging.Normalized();
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Email.Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.Role).ThenBy(u => u.FullName)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        return new PagedResult<UserDto>(items.Select(u => u.ToDto()).ToList(), page, size, total);
    }

    public async Task<UserDto> GetAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        RequireAdmin(caller);
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException("User not found.");
        return user.ToDto();
    }

    public async Task<UserDto> CreateAsync(Caller caller, CreateUserRequest request, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new BusinessRuleException($"A user with email '{email}' already exists.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return user.ToDto();
    }

    public async Task<UserDto> UpdateAsync(Caller caller, Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException("User not found.");

        // Guard against an admin locking themselves out of the system.
        if (user.Id == caller.UserId && !request.IsActive)
            throw new BusinessRuleException("You cannot deactivate your own account.");

        user.FullName = request.FullName.Trim();
        user.IsActive = request.IsActive;

        if (!string.IsNullOrWhiteSpace(request.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        await _db.SaveChangesAsync(ct);
        return user.ToDto();
    }

    public async Task DeleteAsync(Caller caller, Guid id, CancellationToken ct = default)
    {
        RequireAdmin(caller);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException("User not found.");

        if (user.Id == caller.UserId)
            throw new BusinessRuleException("You cannot delete your own account.");

        // Refuse to orphan academic records; deactivation is the safe alternative.
        if (await _db.Assignments.AnyAsync(a => a.TeacherId == id, ct))
            throw new BusinessRuleException("This teacher has assignments. Deactivate the account instead of deleting it.");

        if (await _db.Submissions.AnyAsync(s => s.StudentId == id, ct))
            throw new BusinessRuleException("This student has submissions. Deactivate the account instead of deleting it.");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync(ct);
    }
}
