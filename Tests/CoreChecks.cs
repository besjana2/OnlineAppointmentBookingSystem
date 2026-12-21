#nullable enable
using System.Xml.Linq;
using Termini.Application;
using Termini.Domain;

internal static class CoreChecks
{
    static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Console.WriteLine("PASS " + label);
    }

    public static void Run()
    {
        foreach (var (project, allowed) in new Dictionary<string, string[]>
        {
            ["Domain"] = [],
            ["Application"] = ["Domain"],
            ["Infrastructure"] = ["Application", "Domain"],
            ["Web"] = ["Domain", "Application", "Infrastructure"]
        })
        {
            var xml = XDocument.Load(Path.Combine(project, project + ".csproj"));
            var refs = xml.Descendants("ProjectReference")
                .Select(x => Path.GetFileNameWithoutExtension(x.Attribute("Include")!.Value.Replace((char)92, '/')));
            var core = project is "Domain" or "Application";
            Check(refs.All(r => allowed.Contains(r)) && (!core ||
                (xml.Root!.Attribute("Sdk")?.Value == "Microsoft.NET.Sdk" &&
                !xml.Descendants("PackageReference").Any() && !xml.Descendants("FrameworkReference").Any())),
                project + " dependency direction");
        }

        var day = new DateTime(2026, 12, 21);
        var slots = ClinicCalendar.DefaultSlots(day).ToArray();
        Check(slots.Distinct().Count() == 60 && slots.All(x => x > day &&
            x.Date <= day.AddDays(14) && x.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)),
            "two-week calendar");
        Check(!ClinicCalendar.CanSchedule(day, day, TimeZoneInfo.Utc) &&
            ClinicCalendar.CanSchedule(day.AddMinutes(1), day, TimeZoneInfo.Utc), "future boundary");
        var patient = new Actor("test1");
        Check(!patient.Can("open") && !patient.Can("createDoctor") && !patient.Can("unknown"),
            "default deny");
        var fake = new MemoryAppointments();
        var service = new BookingService(fake, fake, fake);
        try
        {
            service.Apply(patient, "confirm", 1, 0, 1);
            throw new Exception("Unauthorized confirmation");
        }
        catch (UseCaseException ex)
        {
            Check(ex.Reason == Failure.Forbidden && fake.Writes == 0, "reject before storage");
        }
        service.Apply(new Actor("@arta"), "confirm", 1, 0, 17);
        Check(fake.Writes == 1, "forward physician identity and revision");
        try
        {
            service.Apply(patient, "book", 1, 0, 0);
            throw new Exception("Missing conflict");
        }
        catch (UseCaseException ex)
        {
            Check(ex.Reason == Failure.Conflict, "map unavailable booking to conflict");
        }
    }

    sealed class MemoryAppointments : IAppointmentRepository, IDoctorRepository, IScheduleRepository
    {
        public int Writes { get; private set; }
        public string? DoctorName(string user) => user == "@arta" ? "Dr. Arta" : null;
        public bool Review(long id, long revision, string user, string doctor, string op)
        {
            Writes++;
            return id == 1 && revision == 17 && user == "@arta" && doctor == "Dr. Arta" && op == "confirm";
        }
        public bool Change(string op, long id, long from, string user) => false;
        public List<HistoryEntry> History(string user) => throw new NotSupportedException();
        public List<DoctorProfile> Directory() => throw new NotSupportedException();
        public void CreateDoctor(string username, string hash, string display, string specialty) => throw new NotSupportedException();
        public bool UpdateDoctor(string username, string specialty, bool accepting) => throw new NotSupportedException();
        public List<SlotView> List(string user, bool staff, string? doctor) => throw new NotSupportedException();
        public bool SetAvailability(long slot, string actor, bool open) => throw new NotSupportedException();
        public bool AddSlot(string doctor, string start, string actor) => throw new NotSupportedException();
    }
}
