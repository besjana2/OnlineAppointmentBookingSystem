using Microsoft.Data.Sqlite;

class Schedule(string file)
{
    SqliteConnection Open(){
        var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=file,DefaultTimeout=5}.ToString());
        db.Open();
        return db;
    }
    static SqliteCommand Query(SqliteConnection db,string sql,params object[] values){
        var cmd=db.CreateCommand();
        cmd.CommandText=sql;
        for(int i=0;i<values.Length;i++) cmd.Parameters.AddWithValue("@p"+i,values[i]);
        return cmd;
    }
    public bool Ready(){
        try {
            using var db=Open();
            using var cmd=Query(db,"SELECT COUNT(*) FROM slots");
            return cmd.ExecuteScalar() is long;
        } catch(SqliteException){return false;}
    }
    public void Seed(string staff,string password){
        using var db=Open();
        using var tx=db.BeginTransaction();
        void Execute(string sql,params object[] args){
            using var cmd=Query(db,sql,args);
            cmd.Transaction=tx;
            cmd.ExecuteNonQuery();
        }
        Execute(@"CREATE TABLE IF NOT EXISTS users(name TEXT PRIMARY KEY,hash TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS slots(id INTEGER PRIMARY KEY,doctor TEXT,start TEXT,patient TEXT REFERENCES users(name),
        blocked INTEGER DEFAULT 0, UNIQUE(doctor,start), CHECK(blocked=0 OR patient IS NULL));
        CREATE UNIQUE INDEX IF NOT EXISTS one_visit ON slots(patient,start) WHERE patient IS NOT NULL;");
        Execute("INSERT OR IGNORE INTO users VALUES(@p0,@p1)",staff,password);
        Execute(@"CREATE TABLE IF NOT EXISTS events(
            id INTEGER PRIMARY KEY AUTOINCREMENT, slot INTEGER NOT NULL REFERENCES slots(id),
            patient TEXT, action TEXT NOT NULL, actor TEXT NOT NULL, at TEXT DEFAULT CURRENT_TIMESTAMP);
            CREATE INDEX IF NOT EXISTS by_slot ON events(slot,id);
            CREATE INDEX IF NOT EXISTS by_patient ON events(patient,id);
            INSERT INTO events(slot,patient,action,actor)
            SELECT id,patient,'import','system' FROM slots s WHERE patient IS NOT NULL
            AND NOT EXISTS(SELECT 1 FROM events e WHERE e.slot=s.id);");
        for(int i=1;i<=14;i++){
            var day=DateTime.Today.AddDays(i);
            if(day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)continue;
            foreach(var doctor in new[]{"Dr. Arta Berisha","Dr. Luan Gashi"})
                foreach(int hour in new[]{9,10,11,13,14,15})
                    Execute("INSERT OR IGNORE INTO slots(doctor,start) VALUES(@p0,@p1)",doctor,day.AddHours(hour).ToString("yyyy-MM-dd HH:mm"));
        }
        tx.Commit();
    }
    public void AddUser(string name,string hash){
        using var db=Open();
        using var cmd=Query(db,"INSERT INTO users VALUES(@p0,@p1)",name,hash);
        cmd.ExecuteNonQuery();
    }
    public string? Password(string name){
        using var db=Open();
        using var cmd=Query(db,"SELECT hash FROM users WHERE name=@p0",name);
        return cmd.ExecuteScalar() as string;
    }
    public List<object> List(string user,bool staff){
        using var db=Open();
        using var cmd=Query(db,@"SELECT id,doctor,start,CASE WHEN blocked THEN 'closed' WHEN patient IS NULL THEN 'free'
        WHEN patient=@p0 THEN 'mine' ELSE 'busy' END,CASE WHEN @p1 THEN patient END
        FROM slots WHERE start>datetime('now','localtime') ORDER BY start,doctor",user,staff);
        using var r=cmd.ExecuteReader();
        var rows=new List<object>();
        while(r.Read())rows.Add(new {id=r.GetInt64(0),doctor=r.GetString(1),start=r.GetString(2),state=r.GetString(3),patient=r.IsDBNull(4)?null:r.GetString(4)});
        return rows;
    }
    public List<object> History(string user){
        using var db=Open();
        using var cmd=Query(db,@"SELECT s.doctor,s.start,e.action,datetime(e.at,'localtime'),e.patient
            FROM events e JOIN slots s ON s.id=e.slot
            WHERE e.patient=@p0 OR @p1 ORDER BY e.id DESC LIMIT 50",user,user=="klinika");
        using var r=cmd.ExecuteReader();
        var rows=new List<object>();
        while(r.Read()) rows.Add(new {doctor=r.GetString(0),start=r.GetString(1),action=r.GetString(2),
            at=r.GetString(3),patient=r.IsDBNull(4)?null:r.GetString(4)});
        return rows;
    }
    public bool Change(string op,long id,long from,string user){
        using var db=Open();
        using var tx=db.BeginTransaction();
        bool Update(string change,long key){
            using var cmd=Query(db,"UPDATE OR IGNORE slots SET "+change+" AND id=@p0 AND start>datetime('now','localtime')",key,user);
            cmd.Transaction=tx;
            return cmd.ExecuteNonQuery()==1;
        }
        const string release="patient=NULL WHERE patient=@p1";
        const string reserve="patient=@p1 WHERE patient IS NULL AND blocked=0";
        bool ok=op switch{
            "book"=>Update(reserve,id),
            "move"=>from!=id && Update(release,from) && Update(reserve,id),
            "cancel"=>Update(release,id),
            "toggle"=>Update("blocked=1-blocked WHERE patient IS NULL",id),
            _=>false
        };
        void Record(long slot,string action){
            using var log=Query(db,@"INSERT INTO events(slot,patient,action,actor)
                SELECT id,CASE WHEN @p1='toggle' THEN NULL ELSE @p2 END,
                CASE WHEN @p1='toggle' THEN CASE WHEN blocked THEN 'close' ELSE 'open' END ELSE @p1 END,@p2
                FROM slots WHERE id=@p0",slot,action,user);
            log.Transaction=tx;
            log.ExecuteNonQuery();
        }
        if(ok){
            if(op=="move")Record(from,"release");
            Record(id,op);
            tx.Commit();
        }
        return ok;
    }
}
