using Microsoft.Data.Sqlite;

partial class Schedule
{
    static void GenerateSlots(SqliteConnection db, SqliteTransaction tx, string name)
    {
        var today=DateTime.Today;
        for(int day=1; day<=14; day++){
            var date=today.AddDays(day);
            if(date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            foreach(int hour in new[]{9,10,11,13,14,15}){
                using var cmd=Query(db,"INSERT OR IGNORE INTO slots(doctor,start) VALUES(@p0,@p1)",
                    name,date.AddHours(hour).ToString("yyyy-MM-dd HH:mm",System.Globalization.CultureInfo.InvariantCulture));
                cmd.Transaction=tx;
                cmd.ExecuteNonQuery();
            }
        }
    }

    public string? DoctorName(string user){
        if(!user.StartsWith('@'))return null;
        using var db=Open();
        using var cmd=Query(db,"SELECT display FROM doctors WHERE username=@p0",user);
        return cmd.ExecuteScalar() as string;
    }
}
