using Microsoft.AspNetCore.Identity;
using Termini.Application;

internal sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<string> hasher = new();

    public string Hash(string name, string password) => hasher.HashPassword(name, password);

    public bool Verify(string name, string hash, string password) =>
        hasher.VerifyHashedPassword(name, hash, password) != PasswordVerificationResult.Failed;
}
