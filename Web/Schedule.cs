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
}
