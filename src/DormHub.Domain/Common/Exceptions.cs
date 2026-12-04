namespace DormHub.Domain.Common;

/// <summary>Raised when an operation violates a business rule (HTTP 409/422).</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}

/// <summary>Raised when a requested entity does not exist (HTTP 404).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>Raised when credentials are invalid (HTTP 401).</summary>
public class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException(string message) : base(message) { }
}

/// <summary>Raised when a user accesses data that is not theirs (HTTP 403).</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
