sealed class BookingService(Schedule repository)
{
    public static readonly Dictionary<string,string> DemoDoctors = new(){
        ["@arta"]="Dr. Arta Berisha",
        ["@luan"]="Dr. Luan Gashi"
    };
    public static string Role(string user) =>
        user=="klinika" ? "staff" : user.StartsWith("@") ? "doctor" : "patient";

    public bool Allowed(string user,string op) =>
        Role(user) switch {
            "staff" => op is "toggle" or "open" or "close",
            "doctor" => op is "confirm" or "reject" or "open" or "close",
            _ => op is "book" or "move" or "cancel"
        };

    public bool Apply(string user,string op,Input input) =>
        Allowed(user,op) && (op is "open" or "close"
            ? repository.SetAvailability(input.Id,user,op=="open")
            : repository.DoctorName(user) is string doctor
            ? repository.Review(input.Id,input.Revision,user,doctor,op)
            : repository.Change(op,input.Id,input.From,user));
}
