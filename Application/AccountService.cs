using Termini.Domain;

namespace Termini.Application;

public sealed class AccountService(IUserRepository users, IDoctorRepository doctors, IPasswordService passwords)
{
    public string Authenticate(string? username, string? password, bool register)
    {
        var name = username?.Trim().ToLowerInvariant() ?? "";
        bool physician = !register && doctors.DoctorName(name) != null;
        if ((!physician && !System.Text.RegularExpressions.Regex.IsMatch(name, @"^[a-z0-9_.-]{3,32}\z"))
            || password is not { Length: >= 8 and <= 128 })
            throw new UseCaseException(Failure.Invalid,
                "Emri kërkon 3–32 karaktere (a–z, 0–9, _ . -). Fjalëkalimi kërkon 8–128 karaktere.");

        if (register)
        {
            try { users.AddUser(name, passwords.Hash(name, password)); }
            catch (DuplicateRecordException)
            {
                throw new UseCaseException(Failure.Conflict, "Emri është në përdorim.");
            }
        }
        else if (users.Password(name) is not string hash || !passwords.Verify(name, hash, password))
            throw new UseCaseException(Failure.Unauthorized, "Të dhëna të gabuara.");
        return name;
    }
}
