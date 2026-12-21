using System.Net.Http.Json;
using System.Text.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
CoreChecks.Run();
if (args.Contains("--core")) return;
var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
var socket = new TcpListener(IPAddress.Loopback, 0);
socket.Start();
var url = "http://127.0.0.1:" + ((IPEndPoint)socket.LocalEndpoint).Port;
socket.Stop();
var file = Path.GetFullPath(Guid.NewGuid() + ".db");
var info = new ProcessStartInfo("dotnet", $"bin/{configuration}/net9.0/Web.dll --urls " + url) { WorkingDirectory = "Web", UseShellExecute = false };
info.Environment["TERM_DB"] = file;
info.Environment["TERM_DOCTOR_PASSWORD"] = "Test!2026";
using var server = Process.Start(info)!;
try
{
    HttpClient Client()
    {
        var c = new HttpClient() { BaseAddress = new Uri(url) };
        c.DefaultRequestHeaders.Add("X-Termini", "1"); return c;
    }
    using var a = Client(); using var b = Client(); using var admin = Client();
    for (int i = 0; i < 60; i++) { try { if ((await a.GetStringAsync("/")).Contains("Termini")) break; } catch (HttpRequestException) { await Task.Delay(150); } }
    async Task<int> Post(HttpClient c, string op, object data) => (int)(await c.PostAsJsonAsync("/api/" + op, data)).StatusCode;
    void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    async Task<JsonElement[]> Slots(HttpClient c)
    {
        var r = await c.PostAsJsonAsync("/api/list", new { });
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("slots").EnumerateArray().ToArray();
    }
    Check(await Post(a, "list", new { }) == 401, "anonymous");
    var login = new { name = "pacienti", pass = "Password1" };
    Check(await Post(a, "register", login) == 200 && await Post(b, "register", new { name = "tjetri", pass = "Password2" }) == 200, "register");
    Check(await Post(admin, "login", new { name = "klinika", pass = "Demo!2026" }) == 200, "staff");
    var ids = (await Slots(a)).Select(s => s.GetProperty("id").GetInt32()).ToArray();
    var id = ids[0];
    Check(await Post(a, "toggle", new { id }) == 403, "role");
    Check(await Post(admin, "toggle", new { id }) == 200 && await Post(a, "book", new { id }) == 409 && await Post(admin, "toggle", new { id }) == 200, "blocked");
    var codes = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Post(i % 2 == 0 ? a : b, "book", new { id })));
    Check(codes.Count(x => x == 200) == 1 && codes.Count(x => x == 409) == 19, "race 1/20");
    bool Mine(JsonElement s) => s.GetProperty("state").GetString() == "mine";
    var (winner, other) = Mine((await Slots(a))[0]) ? (a, b) : (b, a);
    Check(await Post(other, "cancel", new { id }) == 409 && (await Slots(other))[0].GetProperty("patient").ValueKind == JsonValueKind.Null, "privacy");
    Check(await Post(other, "book", new { id = ids[2] }) == 200 && await Post(winner, "move", new { from = id, id = ids[2] }) == 409 && Mine((await Slots(winner))[0]), "rollback");
    Check(await Post(winner, "move", new { from = id, id = ids[4] }) == 200 && await Post(winner, "cancel", new { id = ids[4] }) == 200, "move cancel");
    Check(await Post(a, "logout", new { }) == 200 && await Post(a, "list", new { }) == 401 && await Post(a, "login", login) == 200, "session");
    using var arta = Client();
    using var luan = Client();
    async Task<JsonElement[]> History(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/history", new { });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement[]>())!;
    }
    Check((await a.GetAsync("/health")).IsSuccessStatusCode, "health");
    Check(await Post(arta, "register", new { name = "@arta", pass = "Test!2026" }) == 400, "reserved identities");
    Check(await Post(arta, "login", new { name = "@arta", pass = "Test!2026" }) == 200 &&
          await Post(luan, "login", new { name = "@luan", pass = "Test!2026" }) == 200, "doctor login");
    Check((await Slots(arta)).All(s => s.GetProperty("doctor").GetString() == "Dr. Arta Berisha") &&
          (await History(luan)).Length == 0, "doctor isolation");
    Check(await Post(arta, "book", new { id }) == 403 && await Post(a, "confirm", new { id }) == 403, "operation policy");
    Check(await Post(a, "book", new { id }) == 200, "pending booking");
    var revision = (await Slots(arta))[0].GetProperty("revision").GetInt64();
    Check(await Post(luan, "confirm", new { id, revision }) == 409, "cross-doctor refusal");
    Check(await Post(a, "cancel", new { id }) == 200 && await Post(b, "book", new { id }) == 200 &&
          await Post(arta, "confirm", new { id, revision }) == 409, "stale review");
    revision = (await Slots(arta))[0].GetProperty("revision").GetInt64();
    Check(await Post(arta, "reject", new { id, revision }) == 200 && await Post(a, "book", new { id }) == 200, "rejection frees slot");
    revision = (await Slots(arta))[0].GetProperty("revision").GetInt64();
    Check(await Post(arta, "confirm", new { id, revision }) == 200 &&
          (await Slots(a))[0].GetProperty("status").GetString() == "confirmed" &&
          await Post(arta, "reject", new { id, revision }) == 409, "single decision");
    var history = await History(a);
    Check(history.All(e => e.GetProperty("patient").GetString() == "pacienti") &&
          history[0].GetProperty("action").GetString() == "confirm" &&
          (await History(b)).Any(e => e.GetProperty("action").GetString() == "reject"), "private event history");
    using var elira = Client();
    var profile = new { name = "@elira", display = "Elira Krasniqi", specialty = "Kardiologji", pass = "Test!2026" };
    Check(await Post(a, "createDoctor", profile) == 403 && await Post(arta, "doctors", new { }) == 403, "admin only directory");
    Check(await Post(admin, "createDoctor", new { name = "@bad", display = "Test", specialty = "Test", pass = "12345678" }) == 400, "invalid profile");
    Check(await Post(admin, "createDoctor", profile) == 200 && await Post(admin, "createDoctor", profile) == 409, "unique physician");
    Check(await Post(admin, "createDoctor", new { name = "@duplicate", profile.display, profile.specialty, profile.pass }) == 409 &&
          await Post(elira, "login", new { name = "@duplicate", profile.pass }) != 200, "duplicate profile rollback");
    Check(await Post(elira, "login", profile) == 200, "new physician login");
    var schedule = await Slots(elira);
    Check(schedule.Length == 60 && schedule.All(s => s.GetProperty("doctor").GetString() == "Dr. Elira Krasniqi" &&
          s.GetProperty("specialty").GetString() == profile.specialty), "automatic calendar and scope");
    var slot = schedule[20].GetProperty("id").GetInt32();
    var next = schedule[21].GetProperty("id").GetInt32();
    Check(await Post(a, "book", new { id = slot }) == 200, "patient books new doctor");
    var pause = new { profile.name, specialty = "Pediatri", accepting = false };
    Check(await Post(elira, "updateDoctor", pause) == 403 && await Post(admin, "updateDoctor", pause) == 200 &&
          await Post(b, "book", new { id = next }) == 409, "pause rejects stale requests");
    var existing = (await Slots(elira))[20];
    Check(existing.GetProperty("patient").GetString() == "pacienti" &&
          existing.GetProperty("specialty").GetString() == "Pediatri" &&
          await Post(elira, "confirm", new { id = slot, revision = existing.GetProperty("revision").GetInt64() }) == 200, "existing visit preserved");
    Check(await Post(admin, "updateDoctor", new { profile.name, profile.specialty, accepting = true }) == 200 &&
          await Post(b, "book", new { id = next }) == 200, "resume bookings");
    var custom = new { doctor = "Dr. Arta Berisha", start = DateTime.Today.AddDays(21).ToString("yyyy-MM-dd") + " 16:30" };
    Check(await Post(a, "addSlot", custom) == 403 && await Post(arta, "addSlot", custom) == 403, "only staff creates slots");
    Check(await Post(admin, "addSlot", new { custom.doctor, start = "2000-01-01 12:00" }) == 400 &&
          await Post(admin, "addSlot", new { custom.doctor, start = "2030-02-30 13:00" }) == 400, "invalid dates");
    Check(await Post(admin, "addSlot", new { doctor = "Unknown", custom.start }) == 409, "unknown physician");
    Check(await Post(admin, "addSlot", custom) == 200 && await Post(admin, "addSlot", custom) == 409, "unique custom slot");
    var customId = (await Slots(arta)).Single(x => x.GetProperty("start").GetString() == custom.start).GetProperty("id").GetInt32();
    var target = new { id = customId };
    Check(await Post(luan, "close", target) == 409 && await Post(a, "close", target) == 403, "cross-doctor closure blocked");
    Check(await Post(arta, "close", target) == 200 && await Post(arta, "close", target) == 409 &&
          await Post(b, "book", target) == 409, "closed stays closed");
    Check(await Post(luan, "open", target) == 409 && await Post(arta, "open", target) == 200, "only owner can reopen as doctor");
    Check(await Post(b, "book", target) == 200 && await Post(arta, "close", target) == 409 &&
          await Post(admin, "close", target) == 409, "protect booked slots");
    Check(await Post(b, "cancel", target) == 200 && await Post(admin, "close", target) == 200 &&
          await Post(admin, "open", target) == 200, "staff availability");
    Check((await History(arta)).Any(e => e.GetProperty("action").GetString() == "addSlot") &&
          !(await History(luan)).Any(e => e.GetProperty("start").GetString() == custom.start), "availability history isolation");
    var times = new List<double>();
    for (int i = 0; i < 50; i++) { var sw = Stopwatch.StartNew(); await Slots(a); times.Add(sw.Elapsed.TotalMilliseconds); }
    Console.WriteLine($"p95 {times.Order().ElementAt(47):F2} ms");
}
finally { if (!server.HasExited) server.Kill(true); server.WaitForExit(); File.Delete(file); }
