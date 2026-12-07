using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using TaskSync.Domain.Shared;
using TaskSync.Domain.User;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DatabaseContext _dbContext;
    private readonly IPasswordHasher<UserEntity> _hasher;

    public UserRepository(DatabaseContext dbContext, IPasswordHasher<UserEntity> hasher)
    {
        _dbContext = dbContext;
        _hasher = hasher;
    }
    
    public Task<User[]> SearchUsersAsync(string searchText)
    {
        throw new NotImplementedException();
    }

    public async Task<User[]> FindUsersAsync(string[] userIds)
    {
        if (userIds.Length == 0)
        {
            return [];
        }

        var userRecords = await _dbContext.Users.Where(u => userIds.Contains(u.Id)).ToListAsync(); 
        var users = userRecords.Select(u => new User
        {
            Id = u.Id,
            ExternalUserId = u.ExternalUserId,
            Username = u.UserName,
            Email = u.Email ?? string.Empty,
            Picture = u.Picture
        });

        return users.ToArray();
    }

    public async Task<User?> FindUserByIdAsync(string userId)
    {
        var entity = await _dbContext.Users.FindAsync(userId);

        return entity?.ToUser();
    }

    public async Task<User[]> FindUsersAsync(int pageNumber, int pageSize)
    {
        if (pageNumber <= 0) pageNumber = 1;
        if (pageSize <= 0) pageSize = 10;
        
        var skip = (pageNumber - 1) * pageSize;
        
        var userEntities = await _dbContext.Users
            .OrderBy(u => u.UserName)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync();
        
        var users = userEntities.Select(u => u.ToUser());

        return users.ToArray();
    }

    public async Task<Result<string>> SaveNewUserAsync(User user, string password)
    {
        var entity = new UserEntity
        {
            Email = user.Email, UserName = user.Username, Picture = user.Picture,
        };
        
        var passwordHash = _hasher.HashPassword(entity, password);
        entity.PasswordHash = passwordHash;
        
        await _dbContext.Users.AddAsync(entity);
        
        await _dbContext.SaveChangesAsync();

        return Result<string>.Ok(entity.Id);
    }

    public async Task<Result<bool>> VerifyPasswordAsync(string email, string passwordHash, string password)
    {
        var user = await FindByEmailAsync(email);
        if (user == null)
        {
            return Result<bool>.Fail();
        }

        var result = _hasher.VerifyHashedPassword(user, passwordHash, password);
        return result == PasswordVerificationResult.Success
            ? Result<bool>.Ok(true)
            : Result<bool>.Fail();
    }

    public async Task<string> SaveNewExternalUserAsync(User user)
    {
        var entity = new UserEntity
        {
            ExternalUserId = user.ExternalUserId, Email = user.Email, UserName = user.Username, Picture = user.Picture,
        };
        
        await _dbContext.Users.AddAsync(entity);
        
        await _dbContext.SaveChangesAsync();

        return entity.Id;
    }

    public async Task<string> UpdateUserAsync(User user)
    {
        var entity = await _dbContext.Users.FindAsync(user.Id);

        if (entity == null)
        {
            return string.Empty;
        }
        
        entity.Update(user);
        
        _dbContext.Users.Update(entity);
        await _dbContext.SaveChangesAsync();
        
        return entity.Id;
    }

    public async Task<User?> FindUserByExternalUserIdAsync(string externalUserId)
    {
        var entity = await _dbContext.Users.Where(u => u.ExternalUserId == externalUserId).FirstOrDefaultAsync();
        
        return entity?.ToUser();
    }

    public async Task<User?> FindUserByEmailAsync(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }
        
        var entity = await FindByEmailAsync(email);
        return entity?.ToUser();
    }

    private async Task<UserEntity?> FindByEmailAsync(string email)
    {
        var entity = await _dbContext.Users.FirstOrDefaultAsync(u => 
            !string.IsNullOrWhiteSpace(u.Email) && u.Email.ToLower() == email.ToLower());
        return entity;
    }
}