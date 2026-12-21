sealed class BookingService(Schedule repository)
{
    public bool Allowed(string user,string op) =>
        user=="klinika" ? op=="toggle" : op is "book" or "move" or "cancel";

    public bool Apply(string user,string op,Input input) =>
        Allowed(user,op) && repository.Change(op,input.Id,input.From,user);
}
