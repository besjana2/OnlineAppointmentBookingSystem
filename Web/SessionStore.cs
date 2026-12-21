using System.Collections.Concurrent;
using System.Security.Cryptography;
using Termini.Domain;

internal sealed class SessionStore(TimeProvider clock)
{
    private readonly ConcurrentDictionary<string, (Actor Actor, DateTimeOffset Expires)> active = new();
    private static string Token(HttpContext context) => context.Request.Cookies["sid"] ?? "";

    public void Start(HttpContext context, string name)
    {
        active.TryRemove(Token(context), out _);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        active[token] = (new Actor(name), clock.GetUtcNow().AddHours(2));
        context.Response.Cookies.Append("sid", token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Secure = context.Request.IsHttps
        });
    }

    public Actor? Resolve(HttpContext context)
    {
        var token = Token(context);
        if (!active.TryGetValue(token, out var session)) return null;
        if (session.Expires > clock.GetUtcNow()) return session.Actor;
        active.TryRemove(token, out _);
        return null;
    }

    public void End(HttpContext context)
    {
        active.TryRemove(Token(context), out _);
        context.Response.Cookies.Delete("sid", new CookieOptions { Path = "/" });
    }
}
