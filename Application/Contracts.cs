namespace Termini.Application;

public sealed record DoctorProfile(string Username, string Display, string Specialty, bool Accepting);
public sealed record SlotView(long Id, string Doctor, string Start, string State, string? Patient,
    string Specialty, bool Accepting, long Revision, string? Status);
public sealed record HistoryEntry(string Doctor, string Start, string Action, string At, string? Patient);

public interface IUserRepository
{
    void AddUser(string name, string hash);
    string? Password(string name);
}

public interface IDoctorRepository
{
    string? DoctorName(string user);
    List<DoctorProfile> Directory();
    void CreateDoctor(string username, string hash, string display, string specialty);
    bool UpdateDoctor(string username, string specialty, bool accepting);
}

public interface IScheduleRepository
{
    bool AddSlot(string doctor, string start, string actor);
    bool SetAvailability(long slot, string actor, bool open);
    List<SlotView> List(string user, bool staff, string? doctor);
}

public interface IAppointmentRepository
{
    List<HistoryEntry> History(string user);
    bool Review(long id, long revision, string user, string doctor, string op);
    bool Change(string op, long id, long from, string user);
}

public interface IPasswordService
{
    string Hash(string name, string password);
    bool Verify(string name, string hash, string password);
}

public sealed class DuplicateRecordException(Exception cause) : Exception("Duplicate entry", cause);
