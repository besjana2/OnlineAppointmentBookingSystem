using Microsoft.Data.Sqlite;
using Termini.Application;

namespace Termini.Infrastructure;

public sealed partial class SqliteClinic
{
    static void GenerateSlots(SqliteConnection db, SqliteTransaction tx, string name)
    {
        foreach (var date in Termini.Domain.ClinicCalendar.DefaultSlots(DateTime.Today))
        {
            using var cmd = Query(db, "INSERT OR IGNORE INTO slots(doctor,start) VALUES(@p0,@p1)",
                name, date.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
            cmd.Transaction = tx;
            cmd.ExecuteNonQuery();
        }
    }

    public string? DoctorName(string user)
    {
        if (!user.StartsWith('@')) return null;
        using var db = Open();
        using var cmd = Query(db, "SELECT display FROM doctors WHERE username=@p0", user);
        return cmd.ExecuteScalar() as string;
    }

    public List<DoctorProfile> Directory()
    {
        using var db = Open();
        using var cmd = Query(db, "SELECT username,display,specialty,accepting FROM doctors ORDER BY display");
        using var r = cmd.ExecuteReader();
        var rows = new List<DoctorProfile>();
        while (r.Read()) rows.Add(new DoctorProfile(r.GetString(0), r.GetString(1),
            r.GetString(2), r.GetBoolean(3)));
        return rows;
    }

    public void CreateDoctor(string username, string hash, string display, string specialty)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var account = Query(db, "INSERT INTO users(name,hash) VALUES(@p0,@p1)", username, hash);
        account.Transaction = tx;
        InsertUnique(account);
        using var profile = Query(db, "INSERT INTO doctors(username,display,specialty) VALUES(@p0,@p1,@p2)",
            username, display, specialty);
        profile.Transaction = tx;
        InsertUnique(profile);
        GenerateSlots(db, tx, display);
        tx.Commit();
    }

    public bool UpdateDoctor(string username, string specialty, bool accepting)
    {
        using var db = Open();
        using var cmd = Query(db, "UPDATE doctors SET specialty=@p1, accepting=@p2 WHERE username=@p0",
            username, specialty, accepting);
        return cmd.ExecuteNonQuery() == 1;
    }
}
