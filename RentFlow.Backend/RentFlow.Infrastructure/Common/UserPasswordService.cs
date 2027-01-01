using RentFlow.Application.Abstractions;
using RentFlow.Domain.Entities.Identity;
using System.Reflection.Metadata.Ecma335;

namespace RentFlow.Infrastructure.Common;


public sealed class UserPasswordService(IPasswordHasher<UserEntity> hasher) : IUserPasswordService
{
    public string Hash(string password)
        => hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password)
        => hasher.VerifyHashedPassword(null!, passwordHash, password) == PasswordVerificationResult.Success;
}