using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var store = new Schedule(Environment.GetEnvironmentVariable("TERM_DB") ?? "termini.db");
var hash = new PasswordHasher<string>();
const string staff = "klinika";
store.Seed(staff,hash.HashPassword(staff,"Demo!2026"));
app.Run();
