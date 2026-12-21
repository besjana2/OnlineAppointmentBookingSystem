using System.Data.Common;
using Termini.Application;

internal static class ClinicEndpoints
{
    public static IResult Handle(string op, Input input, HttpContext ctx, BookingService bookings,
        AccountService accounts, DoctorService doctors, ScheduleService calendar, SessionStore sessions,
        ILogger<SessionStore> logger)
    {
        IResult Error(int code, string msg) => Results.Json(new { error = msg }, statusCode: code);
        if (ctx.Request.Headers["X-Termini"] != "1") return Error(403, "Kërkesë e palejuar.");
        try
        {
            if (op is "login" or "register")
            {
                var name = accounts.Authenticate(input.Name, input.Pass, op == "register");
                sessions.Start(ctx, name);
                return Results.Ok(new { name });
            }

            var actor = sessions.Resolve(ctx);
            if (actor == null) return Error(401, "Kyçu përsëri.");
            if (op == "logout")
            {
                sessions.End(ctx);
                return Results.Ok();
            }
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
            logger.LogInformation("Veprimi {Op}, termini {Id}", op, input.Id);
            return Results.Ok();
        }
        catch (UseCaseException error)
        {
            return Error(error.Reason switch
            {
                Failure.Invalid => 400,
                Failure.Unauthorized => 401,
                Failure.Forbidden => 403,
                Failure.Conflict => 409,
                _ => 500
            }, error.Message);
        }
        catch (DbException e)
        {
            logger.LogError(e, "Gabim në databazë");
            return Error(503, "Databaza nuk përgjigjet. Rifresko orarin.");
        }
    }
}

internal sealed record Input(string? Name, string? Pass, long Id = 0, long From = 0, long Revision = 0,
    string? Display = null, string? Specialty = null, bool? Accepting = null, string? Doctor = null, string? Start = null);
