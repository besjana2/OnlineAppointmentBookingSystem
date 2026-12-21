using Microsoft.AspNetCore.Identity;
using Termini.Application;
using Termini.Infrastructure;
using System.Data.Common;
using System.Security.Cryptography;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var store = new SqliteClinic(Environment.GetEnvironmentVariable("TERM_DB") ?? "termini.db");
var sessions = new ConcurrentDictionary<string,(string name,DateTime expires)>();
var hash = new PasswordHasher<string>();
const string staff = "klinika";
store.Seed(staff,hash.HashPassword(staff,"Demo!2026"));
foreach(var account in SqliteClinic.DemoDoctors.Keys)
    store.EnsureDoctor(account,hash.HashPassword(account,Environment.GetEnvironmentVariable("TERM_DOCTOR_PASSWORD") ?? "Demo!2026"));
builder.Services.AddSingleton(store);
builder.Services.AddSingleton<IUserRepository>(store);
builder.Services.AddSingleton<IDoctorRepository>(store);
builder.Services.AddSingleton<IAppointmentRepository>(store);
builder.Services.AddSingleton<IScheduleRepository>(store);
builder.Services.AddSingleton<BookingService>();
var app = builder.Build();
app.MapGet("/health", (SqliteClinic db) => db.Ready() ? Results.Ok(new {status="ok"}) : Results.StatusCode(503));
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapPost("/api/{op}", (string op, Input input, HttpContext ctx, BookingService bookings) =>
{
    IResult Error(int code,string msg) => Results.Json(new {error=msg},statusCode:code);
    if(ctx.Request.Headers["X-Termini"]!="1") return Error(403,"Kërkesë e palejuar.");
    var token=ctx.Request.Cookies["sid"]??"";
    try {
        if(op is "login" or "register"){
            var name=input.Name?.Trim().ToLowerInvariant()??"";
            if(!(op=="login" && store.DoctorName(name)!=null) && !System.Text.RegularExpressions.Regex.IsMatch(name,@"^[a-z0-9_.-]{3,32}$") || input.Pass is not {Length:>=8 and <=128})
                return Error(400,"Emri kërkon 3–32 karaktere (a–z, 0–9, _ . -). Fjalëkalimi kërkon 8–128 karaktere.");
            if(op=="register") store.AddUser(name,hash.HashPassword(name,input.Pass));
            else if(store.Password(name) is not string h || hash.VerifyHashedPassword(name,h,input.Pass)==PasswordVerificationResult.Failed)
                return Error(401,"Të dhëna të gabuara.");
            sessions.TryRemove(token,out _);
            token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            sessions[token]=(name,DateTime.UtcNow.AddHours(2));
            ctx.Response.Cookies.Append("sid",token,new(){HttpOnly=true,SameSite=SameSiteMode.Strict,Path="/"});
            return Results.Ok(new {name});
        }
        if(!sessions.TryGetValue(token,out var session)||session.expires<DateTime.UtcNow) return Error(401,"Kyçu përsëri.");
        if(op=="logout"){sessions.TryRemove(token,out _);ctx.Response.Cookies.Delete("sid");return Results.Ok();}
        var user=session.name;
        if(op is "doctors" or "createDoctor" or "updateDoctor"){
            if(user!=staff)return Error(403,"Vetëm administratori mund të menaxhojë mjekët.");
            if(op=="doctors")return Results.Ok(store.Directory());
            var username=(input.Name??"").Trim().ToLowerInvariant();
            var specialty=(input.Specialty??"").Trim();
            var display=(input.Display??"").Trim();
            if(!System.Text.RegularExpressions.Regex.IsMatch(username,@"^@[a-z0-9][a-z0-9._-]{2,30}\z"))
                return Error(400,"Përdor @ dhe 3–31 karaktere, p.sh. @elira.");
            if(!System.Text.RegularExpressions.Regex.IsMatch(specialty,@"^\p{L}[\p{L} .,'()-]{1,59}\z"))
                return Error(400,"Shkruaj specializimin me 2–60 karaktere.");
            if(op=="updateDoctor")
                return input.Accepting is bool active && store.UpdateDoctor(username,specialty,active)
                    ? Results.Ok() : Error(400,"Kontrollo profilin e mjekut.");
            display=System.Text.RegularExpressions.Regex.Replace(display,@"(?i)^dr\.?\s+","").Trim();
            display=System.Text.RegularExpressions.Regex.Replace(display,@"\s+"," ");
            if(display.Length>70 || !System.Text.RegularExpressions.Regex.IsMatch(display,@"^\p{L}[\p{L}'-]*( \p{L}[\p{L}'-]*)+\z"))
                return Error(400,"Shkruaj emrin dhe mbiemrin e mjekut.");
            if(input.Pass is not {Length:>=8 and <=128} || string.IsNullOrWhiteSpace(input.Pass))
                return Error(400,"Fjalëkalimi kërkon 8–128 karaktere.");
            try{store.CreateDoctor(username,hash.HashPassword(username,input.Pass),"Dr. "+display,specialty);}
            catch(DuplicateRecordException){
                return Error(409,"Ky emër mjeku ose përdoruesi ekziston tashmë.");
            }
            return Results.Ok();
        }
        if(op=="addSlot"){
            if(user!=staff)return Error(403,"Vetëm administratori mund të shtojë orare.");
            if(!DateTime.TryParseExact(input.Start,"yyyy-MM-dd HH:mm",
                System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var start)
                || !Termini.Domain.ClinicCalendar.CanSchedule(start,DateTime.Now,TimeZoneInfo.Local))
                return Error(400,"Zgjidh një datë dhe orë të vlefshme në të ardhmen.");
            if(!store.AddSlot(input.Doctor??"",input.Start!,user))
                return Error(409,"Orari ekziston ose mjeku nuk pranon rezervime të reja.");
            return Results.Ok();
        }
        if(op=="history") return Results.Ok(store.History(user));
        if(op=="list") return Results.Ok(new {user,role=BookingService.Role(user),slots=store.List(user,user==staff,store.DoctorName(user))});
        if(!bookings.Allowed(user,op)) return Error(403,"Nuk ke leje.");
        if(!bookings.Apply(user,op,input)) return Error(409,"Orari ka ndryshuar. Zgjidh një termin tjetër.");
        app.Logger.LogInformation("Veprimi {Op}, termini {Id}",op,input.Id);
        return Results.Ok();
    } catch(DuplicateRecordException){return Error(409,"Emri është në përdorim.");}
    catch(DbException e){app.Logger.LogError(e,"Gabim në SQLite");return Error(503,"Databaza nuk përgjigjet. Rifresko orarin.");}
});
app.Run();
