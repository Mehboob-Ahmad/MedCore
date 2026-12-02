namespace MedicHp.Shared.Exceptions;

public class ForbiddenAccessException : BaseException
{
    public ForbiddenAccessException(string message = "You do not have permission to perform this action.")
        : base(message, "FORBIDDEN")
    {
    }
}

