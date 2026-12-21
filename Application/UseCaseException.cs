using Termini.Domain;

namespace Termini.Application;

public enum Failure { Invalid, Unauthorized, Forbidden, Conflict }

public sealed class UseCaseException(Failure reason, string message) : Exception(message)
{
    public Failure Reason { get; } = reason;

    public static void Require(Actor actor, string operation)
    {
        if (!actor.Can(operation))
            throw new UseCaseException(Failure.Forbidden, "Nuk ke leje.");
    }
}
