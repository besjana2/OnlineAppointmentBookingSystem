using Termini.Domain;
using Termini.Application;
using Termini.Infrastructure;
using System.Data.Common;
using System.Security.Cryptography;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var store = new SqliteClinic(Environment.GetEnvironmentVariable("TERM_DB") ?? "termini.db");
var sessions = new ConcurrentDictionary<string,(string name,DateTime expires)>();
var hash = new PasswordService();
const string staff = Actor.StaffAccount;
store.Seed(staff,hash.Hash(staff,"Demo!2026"));
foreach(var account in SqliteClinic.DemoDoctors.Keys)
    store.EnsureDoctor(account,hash.Hash(account,Environment.GetEnvironmentVariable("TERM_DOCTOR_PASSWORD") ?? "Demo!2026"));
builder.Services.AddSingleton(store);
builder.Services.AddSingleton<IUserRepository>(store);
builder.Services.AddSingleton<IDoctorRepository>(store);
builder.Services.AddSingleton<IAppointmentRepository>(store);
builder.Services.AddSingleton<IScheduleRepository>(store);
builder.Services.AddSingleton<IPasswordService>(hash);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AccountService>();
builder.Services.AddSingleton<DoctorService>();
builder.Services.AddSingleton<ScheduleService>();
builder.Services.AddSingleton<BookingService>();
var app = builder.Build();
app.MapGet("/health", (SqliteClinic db) => db.Ready() ? Results.Ok(new {status="ok"}) : Results.StatusCode(503));
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapPost("/api/{op}", (string op, Input input, HttpContext ctx, BookingService bookings,
    AccountService accounts, DoctorService doctors, ScheduleService calendar) =>
{
    IResult Error(int code,string msg) => Results.Json(new {error=msg},statusCode:code);
    if(ctx.Request.Headers["X-Termini"]!="1") return Error(403,"Kërkesë e palejuar.");
    var token=ctx.Request.Cookies["sid"]??"";
    try {
        if(op is "login" or "register"){
            var name = accounts.Authenticate(input.Name, input.Pass, op == "register");
            sessions.TryRemove(token,out _);
            token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            sessions[token]=(name,DateTime.UtcNow.AddHours(2));
            ctx.Response.Cookies.Append("sid",token,new(){HttpOnly=true,SameSite=SameSiteMode.Strict,Path="/"});
            return Results.Ok(new {name});
        }
        if(!sessions.TryGetValue(token,out var session)||session.expires<DateTime.UtcNow) return Error(401,"Kyçu përsëri.");
        if(op=="logout"){sessions.TryRemove(token,out _);ctx.Response.Cookies.Delete("sid");return Results.Ok();}
        var actor = new Actor(session.name);
        switch (op)
        {
            case "doctors": return Results.Ok(doctors.Directory(actor));
            case "history": return Results.Ok(bookings.History(actor));
            case "list": return Results.Ok(calendar.List(actor));
            case "addSlot":
                calendar.Add(actor, input.Doctor, input.Start);
                break;
            case "createDoctor":
            case "updateDoctor":
                doctors.Save(actor, new DoctorInput(input.Name, input.Specialty, input.Display,
                    input.Pass, input.Accepting), op == "createDoctor");
                break;
            default:
                bookings.Apply(actor, op, input.Id, input.From, input.Revision);
                break;
        }
        app.Logger.LogInformation("Veprimi {Op}, termini {Id}",op,input.Id);
        return Results.Ok();
    }
    catch (UseCaseException error)
    {
        return Error(error.Reason switch
        {
            Failure.Invalid => 400, Failure.Unauthorized => 401,
            Failure.Forbidden => 403, Failure.Conflict => 409, _ => 500
        }, error.Message);
    }
    catch(DbException e){app.Logger.LogError(e,"Gabim në SQLite");return Error(503,"Databaza nuk përgjigjet. Rifresko orarin.");}
});
app.Run();

internal sealed record Input(string? Name, string? Pass, long Id = 0, long From = 0, long Revision = 0,
    string? Display = null, string? Specialty = null, bool? Accepting = null, string? Doctor = null, string? Start = null);
