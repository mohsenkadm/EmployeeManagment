namespace EmployeeManagment.Application.Common.Exceptions;

/// <summary>Business validation failure (message is user-facing, Arabic).</summary>
public class ValidationException : Exception
{
    public ValidationException(string message) : base(message)
    {
    }
}
