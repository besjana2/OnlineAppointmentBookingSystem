using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var store = new Schedule(Environment.GetEnvironmentVariable("TERM_DB") ?? "termini.db");
var sessions = new ConcurrentDictionary<string,(string name,DateTime expires)>();
var hash = new PasswordHasher<string>();
const string staff = "klinika";
store.Seed(staff,hash.HashPassword(staff,"Demo!2026"));
foreach(var account in BookingService.Doctors.Keys)
    store.EnsureDoctor(account,hash.HashPassword(account,Environment.GetEnvironmentVariable("TERM_DOCTOR_PASSWORD") ?? "Demo!2026"));
builder.Services.AddSingleton(store);
builder.Services.AddSingleton<BookingService>();
var app = builder.Build();
app.MapGet("/health", (Schedule db) => db.Ready() ? Results.Ok(new {status="ok"}) : Results.StatusCode(503));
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
            if(!(op=="login" && BookingService.Doctors.ContainsKey(name)) && !System.Text.RegularExpressions.Regex.IsMatch(name,@"^[a-z0-9_.-]{3,32}$") || input.Pass is not {Length:>=8 and <=128})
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
        if(op=="history") return Results.Ok(store.History(user));
        if(op=="list") return Results.Ok(new {user,role=BookingService.Role(user),slots=store.List(user,user==staff,BookingService.Doctors.GetValueOrDefault(user))});
        if(!bookings.Allowed(user,op)) return Error(403,"Nuk ke leje.");
        if(!bookings.Apply(user,op,input)) return Error(409,"Orari ka ndryshuar. Zgjidh një termin tjetër.");
        app.Logger.LogInformation("Veprimi {Op}, termini {Id}",op,input.Id);
        return Results.Ok();
    } catch(SqliteException e) when(e.SqliteErrorCode==19){return Error(409,"Emri është në përdorim.");}
    catch(SqliteException e){app.Logger.LogError(e,"Gabim në SQLite");return Error(503,"Databaza nuk përgjigjet. Rifresko orarin.");}
});
app.Run();
record Input(string? Name,string? Pass,long Id=0,long From=0,long Revision=0);
