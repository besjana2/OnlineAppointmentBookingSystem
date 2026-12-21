using Termini.Domain;
sealed class BookingService(Schedule repository)
{
    public static readonly Dictionary<string,string> DemoDoctors = new(){
        ["@arta"]="Dr. Arta Berisha",
        ["@luan"]="Dr. Luan Gashi"
    };
    public static string Role(string user) => new Actor(user).Role.ToString().ToLowerInvariant();
    public bool Allowed(string user,string op) => new Actor(user).Can(op);

    public bool Apply(string user,string op,Input input) =>
        Allowed(user,op) && (op is "open" or "close"
            ? repository.SetAvailability(input.Id,user,op=="open")
            : repository.DoctorName(user) is string doctor
            ? repository.Review(input.Id,input.Revision,user,doctor,op)
            : repository.Change(op,input.Id,input.From,user));
}
