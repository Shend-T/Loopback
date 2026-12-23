using backend.Auth;
using backend.Data;
using backend.DTOs.Auth;
using backend.DTOs.Users;
using backend.Exceptions;
using backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace backend.Services.Users;

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly SecurityOptions _security;

    public UserService(AppDbContext db, IOptions<SecurityOptions> security)
    {
        _db = db;
        _security = security.Value;
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken ct)
    {
        return await _db
            .Users.AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => ToUserResponse(u))
            .ToListAsync(ct);
    }

    public async Task<UserResponse?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await _db
            .Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => ToUserResponse(u))
            .FirstOrDefaultAsync();
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        var userExists = await _db.Users.AnyAsync(
            u => u.Email == request.Email && u.OrganizationId == request.OrganizationId,
            ct
        );

        if (userExists)
        {
            throw new ConflictException(
                $"A user with email {request.Email} already exists in organization: {request.OrganizationId}."
            );
        }

        var user = new User
        {
            OrganizationId = request.OrganizationId,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                request.Password,
                workFactor: _security.RefreshTokenDays
            ),
            Role = request.Role,
        };
        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e)
            when (e.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new ConflictException(
                $"A user with email {request.Email} already exists in organization: {request.OrganizationId}."
            );
        }

        return ToUserResponse(user);
    }

    public async Task<UserResponse> UpdateAsync(
        int id,
        UpdateUserRequest request,
        CallerContext caller,
        CancellationToken ct
    )
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user == null)
        {
            throw new NotFoundException($"User with id: {id} not found");
        }

        if (!await CanModifyUserAsync(caller, user, ct, allowSelf: true))
        {
            throw new UnauthorizedException("You are not authorized for this action");
        }

        var userExists = await _db.Users.AnyAsync(
            u => u.Id != id && u.Email == request.Email && u.OrganizationId == user.OrganizationId,
            ct
        );
        if (userExists)
        {
            throw new ConflictException(
                $"A user with email {request.Email} already exists in their organization."
            );
        }

        user.Email = request.Email;

        if (!string.IsNullOrEmpty(request.Password))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                request.Password,
                workFactor: _security.RefreshTokenDays
            );

            var tokens = await _db
                .RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var t in tokens)
                t.RevokedAt = DateTimeOffset.UtcNow;
        }

        if (request.Role != null && request.Role != user.Role)
        {
            var canChangeRole =
                caller.Id != user.Id
                && (
                    (caller.OrganizationId == user.OrganizationId && caller.Role == UserRole.Admin)
                    || await IsPlatformAdminAsync(caller, ct)
                );

            if (!canChangeRole)
                throw new UnauthorizedException("You can't change this user's role");

            user.Role = (UserRole)request.Role;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new ConflictException(
                $"A user with email {request.Email} already exists in their organization."
            );
        }

        return ToUserResponse(user);
    }

    private async Task<bool> IsPlatformAdminAsync(CallerContext caller, CancellationToken ct)
    {
        var isPlatformUser = await _db.Users.AnyAsync(
            u => u.Id == caller.Id && u.Organization.IsPlatformOrganization,
            ct
        );
        if (isPlatformUser)
            return true;
        return false;
    }

    private async Task<bool> CanModifyUserAsync(
        CallerContext caller,
        User target,
        CancellationToken ct,
        bool allowSelf = false
    )
    {
        if (allowSelf && caller.Id == target.Id)
            return true;
        if (
            caller.OrganizationId == target.OrganizationId
            && (caller.Role == UserRole.Manager || caller.Role == UserRole.Admin)
        )
            return true;
        if (caller.Role == UserRole.Admin)
        {
            var callerOrg = await _db.Organizations.FirstOrDefaultAsync(
                o => o.Id == caller.OrganizationId,
                ct
            );
            if (callerOrg?.IsPlatformOrganization == true)
                return true;
        }
        return false;
    }

    public async Task DeleteAsync(int id, CallerContext caller, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            throw new NotFoundException($"User with id: {id} does not exits");
        }

        bool canDeleteUser = await CanDeleteUserAsync(user, caller, ct);

        if (canDeleteUser)
        {
            user.IsDeleted = true;
            user.DeletedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
        }
        else
        {
            throw new UnauthorizedException("You are not authorized to complete this action");
        }
    }

    private async Task<bool> CanDeleteUserAsync(
        User user,
        CallerContext caller,
        CancellationToken ct
    )
    {
        if (caller.Id == user.Id)
            return false;

        var isPlatformUser = await _db.Users.AnyAsync(
            u =>
                u.Id == caller.Id
                && u.Organization.IsPlatformOrganization
                && u.Role == UserRole.Admin,
            ct
        );
        if (isPlatformUser)
            return true;

        if (caller.OrganizationId == user.OrganizationId && caller.Role == UserRole.Admin)
            return true;

        return false;
    }

    private static UserResponse ToUserResponse(User user) =>
        new UserResponse(user.Id, user.OrganizationId, user.Email, user.Role);
}
