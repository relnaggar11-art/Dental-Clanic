namespace DentalClinic.Domain.Common;

public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}

public sealed class BusinessRuleException : DomainException
{
    public string Code { get; }
    public BusinessRuleException(string message, string code = "business_rule_violation")
        : base(message)
    {
        Code = code;
    }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with identifier '{key}' was not found.") { }

    public NotFoundException(string message) : base(message) { }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message) : base(message) { }
}

public sealed class ForbiddenAccessException : DomainException
{
    public ForbiddenAccessException(string message = "You do not have permission to perform this action.")
        : base(message) { }
}
