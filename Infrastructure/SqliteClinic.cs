using Microsoft.Data.Sqlite;
using Termini.Application;

namespace Termini.Infrastructure;

public sealed partial class SqliteClinic(string file) : IUserRepository, IDoctorRepository, IScheduleRepository, IAppointmentRepository
{
    public static readonly Dictionary<string, string> DemoDoctors = new()
    {
        ["@arta"] = "Dr. Arta Berisha",
        ["@luan"] = "Dr. Luan Gashi"
    };

    SqliteConnection Open()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, DefaultTimeout = 5 }.ToString());
        db.Open();
        return db;
    }
    static SqliteCommand Query(SqliteConnection db, string sql, params object[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("@p" + i, values[i]);
        return cmd;
    }
    static void InsertUnique(SqliteCommand cmd)
    {
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode is 1555 or 2067)
        {
            throw new DuplicateRecordException(ex);
        }
    }

    public bool Ready()
    {
        try
        {
            using var db = Open();
            using var cmd = Query(db, "SELECT COUNT(*) FROM slots");
            return cmd.ExecuteScalar() is long;
        }
        catch (SqliteException) { return false; }
    }
    public void Seed(string staff, string password)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        void Execute(string sql, params object[] args)
        {
            using var cmd = Query(db, sql, args);
            cmd.Transaction = tx;
            cmd.ExecuteNonQuery();
        }
        Execute(@"CREATE TABLE IF NOT EXISTS users(name TEXT PRIMARY KEY,hash TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS slots(id INTEGER PRIMARY KEY,doctor TEXT,start TEXT,patient TEXT REFERENCES users(name),
        blocked INTEGER DEFAULT 0, UNIQUE(doctor,start), CHECK(blocked=0 OR patient IS NULL));
        CREATE UNIQUE INDEX IF NOT EXISTS one_visit ON slots(patient,start) WHERE patient IS NOT NULL;");
        Execute("INSERT OR IGNORE INTO users VALUES(@p0,@p1)", staff, password);
        Execute(@"CREATE TABLE IF NOT EXISTS events(
            id INTEGER PRIMARY KEY AUTOINCREMENT, slot INTEGER NOT NULL REFERENCES slots(id),
            patient TEXT, action TEXT NOT NULL, actor TEXT NOT NULL, at TEXT DEFAULT CURRENT_TIMESTAMP);
            CREATE INDEX IF NOT EXISTS by_slot ON events(slot,id);
            CREATE INDEX IF NOT EXISTS by_patient ON events(patient,id);
            INSERT INTO events(slot,patient,action,actor)
            SELECT id,patient,'import','system' FROM slots s WHERE patient IS NOT NULL
            AND NOT EXISTS(SELECT 1 FROM events e WHERE e.slot=s.id);");
        Execute(@"CREATE TABLE IF NOT EXISTS doctors(
            username TEXT PRIMARY KEY, display TEXT UNIQUE COLLATE NOCASE NOT NULL,
            specialty TEXT NOT NULL, accepting INTEGER NOT NULL DEFAULT 1 CHECK(accepting IN (0,1)))");
        foreach (var pair in DemoDoctors)
            Execute("INSERT OR IGNORE INTO doctors(username,display,specialty) VALUES(@p0,@p1,'Mjekësi e përgjithshme')", pair.Key, pair.Value);
        var names = new List<string>();
        using (var cmd = Query(db, "SELECT display FROM doctors"))
        {
            cmd.Transaction = tx;
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) names.Add(reader.GetString(0));
        }
        foreach (var name in names) GenerateSlots(db, tx, name);
        tx.Commit();
    }
    public void EnsureDoctor(string name, string hash)
    {
        using var db = Open();
        using var cmd = Query(db, "INSERT OR IGNORE INTO users VALUES(@p0,@p1)", name, hash);
        cmd.ExecuteNonQuery();
    }
    public void AddUser(string name, string hash)
    {
        using var db = Open();
        using var cmd = Query(db, "INSERT INTO users VALUES(@p0,@p1)", name, hash);
        InsertUnique(cmd);
    }
    public string? Password(string name)
    {
        using var db = Open();
        using var cmd = Query(db, "SELECT hash FROM users WHERE name=@p0", name);
        return cmd.ExecuteScalar() as string;
    }
    public List<SlotView> List(string user, bool staff, string? doctor)
    {
        using var db = Open();
        using var cmd = Query(db, @"SELECT s.id,doctor,start,CASE WHEN blocked OR (patient IS NULL AND
        (SELECT accepting FROM doctors WHERE display=s.doctor)=0) THEN 'closed' WHEN patient IS NULL THEN 'free'
        WHEN patient=@p0 THEN 'mine' ELSE 'busy' END,CASE WHEN @p1 THEN patient END,
        COALESCE((SELECT MAX(e.id) FROM events e WHERE e.slot=s.id),0),
        CASE WHEN patient IS NULL OR NOT (@p1 OR patient=@p0) THEN NULL
        WHEN (SELECT action FROM events WHERE slot=s.id ORDER BY id DESC LIMIT 1)='confirm'
        THEN 'confirmed' ELSE 'pending' END,
        (SELECT specialty FROM doctors WHERE display=s.doctor),
        (SELECT accepting FROM doctors WHERE display=s.doctor)
        FROM slots s WHERE start>datetime('now','localtime') AND (@p2='' OR doctor=@p2)
        ORDER BY start,doctor", user, staff || doctor != null, doctor ?? "");
        using var r = cmd.ExecuteReader();
        var rows = new List<SlotView>();
        while (r.Read()) rows.Add(new SlotView(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? null : r.GetString(4),
            r.GetString(7), r.GetBoolean(8), doctor == null ? 0 : r.GetInt64(5), r.IsDBNull(6) ? null : r.GetString(6)));
        return rows;
    }
    public bool Review(long id, long revision, string user, string doctor, string op)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var record = Query(db, @"INSERT INTO events(slot,patient,action,actor)
            SELECT s.id,s.patient,@p0,@p1 FROM slots s JOIN events e ON e.slot=s.id
            WHERE s.id=@p2 AND s.doctor=@p3 AND s.start>datetime('now','localtime')
            AND s.patient=e.patient AND e.action IN ('book','move','import')
            AND e.id=@p4 AND e.id=(SELECT MAX(id) FROM events WHERE slot=s.id)", op, user, id, doctor, revision);
        record.Transaction = tx;
        if (record.ExecuteNonQuery() != 1) return false;
        if (op == "reject")
        {
            using var release = Query(db, "UPDATE slots SET patient=NULL WHERE id=@p0", id);
            release.Transaction = tx;
            release.ExecuteNonQuery();
        }
        tx.Commit();
        return true;
    }
    public List<HistoryEntry> History(string user)
    {
        using var db = Open();
        using var cmd = Query(db, @"SELECT s.doctor,s.start,e.action,datetime(e.at,'localtime'),e.patient
            FROM events e JOIN slots s ON s.id=e.slot
            WHERE e.patient=@p0 OR @p1 OR s.doctor=@p2
            ORDER BY e.id DESC LIMIT 50", user, user == "klinika", DoctorName(user) ?? "");
        using var r = cmd.ExecuteReader();
        var rows = new List<HistoryEntry>();
        while (r.Read()) rows.Add(new HistoryEntry(r.GetString(0), r.GetString(1), r.GetString(2),
            r.GetString(3), r.IsDBNull(4) ? null : r.GetString(4)));
        return rows;
    }
    public bool SetAvailability(long slot, string actor, bool open)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var update = Query(db, @"UPDATE slots SET blocked=@p0
            WHERE id=@p1 AND blocked<>@p0 AND patient IS NULL
            AND start>datetime('now','localtime')
            AND doctor IN (SELECT display FROM doctors
                WHERE accepting=1 AND (username=@p2 OR @p2='klinika'))", !open, slot, actor);
        update.Transaction = tx;
        if (update.ExecuteNonQuery() != 1) return false;
        using var log = Query(db, "INSERT INTO events(slot,action,actor) VALUES(@p0,@p1,@p2)",
            slot, open ? "open" : "close", actor);
        log.Transaction = tx;
        log.ExecuteNonQuery();
        tx.Commit();
        return true;
    }
    public bool AddSlot(string doctor, string start, string actor)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var add = Query(db, @"INSERT INTO slots(doctor,start)
            SELECT display,@p1 FROM doctors WHERE display=@p0 AND accepting=1
            AND @p1>datetime('now','localtime')
            ON CONFLICT(doctor,start) DO NOTHING", doctor, start);
        add.Transaction = tx;
        if (add.ExecuteNonQuery() != 1) return false;
        using var log = Query(db, @"INSERT INTO events(slot,action,actor)
            VALUES(last_insert_rowid(),'addSlot',@p0)", actor);
        log.Transaction = tx;
        log.ExecuteNonQuery();
        tx.Commit();
        return true;
    }
    public bool Change(string op, long id, long from, string user)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        bool Update(string change, long key)
        {
            using var cmd = Query(db, "UPDATE OR IGNORE slots SET " + change + " AND id=@p0 AND start>datetime('now','localtime')", key, user);
            cmd.Transaction = tx;
            return cmd.ExecuteNonQuery() == 1;
        }
        const string release = "patient=NULL WHERE patient=@p1";
        const string reserve = "patient=@p1 WHERE patient IS NULL AND blocked=0 AND doctor IN (SELECT display FROM doctors WHERE accepting=1)";
        bool ok = op switch
        {
            "book" => Update(reserve, id),
            "move" => from != id && Update(release, from) && Update(reserve, id),
            "cancel" => Update(release, id),
            "toggle" => Update("blocked=1-blocked WHERE patient IS NULL AND doctor IN (SELECT display FROM doctors WHERE accepting=1)", id),
            _ => false
        };
        void Record(long slot, string action)
        {
            using var log = Query(db, @"INSERT INTO events(slot,patient,action,actor)
                SELECT id,CASE WHEN @p1='toggle' THEN NULL ELSE @p2 END,
                CASE WHEN @p1='toggle' THEN CASE WHEN blocked THEN 'close' ELSE 'open' END ELSE @p1 END,@p2
                FROM slots WHERE id=@p0", slot, action, user);
            log.Transaction = tx;
            log.ExecuteNonQuery();
        }
        if (ok)
        {
            if (op == "move") Record(from, "release");
            Record(id, op);
            tx.Commit();
        }
        return ok;
    }
}
