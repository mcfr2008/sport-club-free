namespace SportClub.Api.Exceptions;

// One entry of the error catalog: a stable code the client can switch on, the HTTP status,
// and message templates in English and Thai. Templates use {name} placeholders filled from
// the error's args. (The same shape as mcfr2008/ecosystem's Shared.Api.)
public record ErrorDefinition(string Code, int Status, string En, string Th);

// The whole catalog, as GET /api/v1/error-codes serves it.
public record ErrorCatalog(IReadOnlyList<ErrorDefinition> Errors);
