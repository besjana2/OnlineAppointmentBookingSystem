using Termini.Domain;
using Termini.Application;
using Termini.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var store = new SqliteClinic(Environment.GetEnvironmentVariable("TERM_DB") ?? "termini.db");
builder.Services.AddSingleton<SessionStore>();
var hash = new PasswordService();
const string staff = Actor.StaffAccount;
store.Seed(staff, hash.Hash(staff, "Demo!2026"));
foreach (var account in SqliteClinic.DemoDoctors.Keys)
    store.EnsureDoctor(account, hash.Hash(account, Environment.GetEnvironmentVariable("TERM_DOCTOR_PASSWORD") ?? "Demo!2026"));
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
app.MapGet("/health", (SqliteClinic db) => db.Ready() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503));
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapPost("/api/{op}", ClinicEndpoints.Handle);
app.Run();
