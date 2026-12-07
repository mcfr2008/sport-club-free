namespace SportClub.Api.Exceptions;

// Thrown by services for expected failures (business rules, conflicts).
// ApiExceptionHandler turns it into a ProblemDetails response with the error's status,
// English detail, "code" and "args" (for Thai or any other UI text).
// Create instances through the factory methods of CommonErrors and Errors.
public class ApiException : Exception
{
    public ApiException(ErrorDefinition definition, IReadOnlyDictionary<string, object?> args)
        : base(Render(definition.En, args))
    {
        Definition = definition;
        Args = args;
    }

    public ErrorDefinition Definition { get; }
    public IReadOnlyDictionary<string, object?> Args { get; }

    public static string Render(string template, IReadOnlyDictionary<string, object?> args)
    {
        var text = template;
        foreach (var (name, value) in args)
        {
            var rendered = value is IEnumerable<string> list ? string.Join(", ", list) : value?.ToString() ?? "";
            text = text.Replace("{" + name + "}", rendered);
        }
        return text;
    }
}
