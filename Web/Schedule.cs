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
        if(ok)tx.Commit();
        return ok;
    }
}
