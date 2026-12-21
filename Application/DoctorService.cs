using Termini.Domain;

namespace Termini.Application;

public sealed record DoctorInput(string? Name, string? Specialty, string? Display, string? Pass, bool? Accepting);

public sealed class DoctorService(IDoctorRepository doctors, IPasswordService passwords)
{
    public List<DoctorProfile> Directory(Actor actor)
    {
        UseCaseException.Require(actor, "doctors");
        return doctors.Directory();
    }

    public void Save(Actor actor, DoctorInput input, bool create)
    {
        UseCaseException.Require(actor, create ? "createDoctor" : "updateDoctor");
        var username = (input.Name ?? "").Trim().ToLowerInvariant();
        var specialty = (input.Specialty ?? "").Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^@[a-z0-9][a-z0-9._-]{2,30}\z"))
            throw new UseCaseException(Failure.Invalid, "Përdor @ dhe 3–31 karaktere, p.sh. @elira.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(specialty, @"^\p{L}[\p{L} .,'()-]{1,59}\z"))
            throw new UseCaseException(Failure.Invalid, "Shkruaj specializimin me 2–60 karaktere.");
        if (!create)
        {
            if (input.Accepting is not bool active || !doctors.UpdateDoctor(username, specialty, active))
                throw new UseCaseException(Failure.Invalid, "Kontrollo profilin e mjekut.");
            return;
        }
        var display = System.Text.RegularExpressions.Regex.Replace((input.Display ?? "").Trim(), @"(?i)^dr\.?\s+", "");
        display = System.Text.RegularExpressions.Regex.Replace(display, @"\s+", " ");
        if (display.Length > 70 || !System.Text.RegularExpressions.Regex.IsMatch(display, @"^\p{L}[\p{L}'-]*( \p{L}[\p{L}'-]*)+\z"))
            throw new UseCaseException(Failure.Invalid, "Shkruaj emrin dhe mbiemrin e mjekut.");
        if (input.Pass is not { Length: >= 8 and <= 128 } || string.IsNullOrWhiteSpace(input.Pass))
            throw new UseCaseException(Failure.Invalid, "Fjalëkalimi kërkon 8–128 karaktere.");
        try { doctors.CreateDoctor(username, passwords.Hash(username, input.Pass), "Dr. " + display, specialty); }
        catch (DuplicateRecordException)
        {
            throw new UseCaseException(Failure.Conflict, "Ky emër mjeku ose përdoruesi ekziston tashmë.");
        }
    }
}
