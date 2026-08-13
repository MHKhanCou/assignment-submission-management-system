namespace AssignmentSystem.Api.Common;

/// <summary>Base for expected, translatable-to-HTTP failures.</summary>
public abstract class AppException : Exception
{
    protected AppException(string message) : base(message) { }
    public abstract int StatusCode { get; }
}

/// <summary>404 - the entity does not exist.</summary>
public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status404NotFound;
}

/// <summary>403 - the caller is authenticated but not allowed to touch this resource.</summary>
public class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status403Forbidden;
}

/// <summary>401 - bad or missing credentials.</summary>
public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status401Unauthorized;
}

/// <summary>409 - the request is well-formed but violates a domain rule.</summary>
public class BusinessRuleException : AppException
{
    public BusinessRuleException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status409Conflict;
}

/// <summary>400 - the request payload itself is invalid.</summary>
public class BadRequestException : AppException
{
    public BadRequestException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status400BadRequest;
}
