using System.Reflection;

namespace SportClub.Api.Exceptions;

// Errors that are not about any one feature: the framework's, and those of If-Match.
// The codes and words are mcfr2008/ecosystem's, so a client that knows those knows these.
// The errors of features are in Errors; CatalogWith puts the two together.
public static class CommonErrors
{
    private const int BadRequest = StatusCodes.Status400BadRequest;

    // ---------------------------------------------------------------- general
    // (produced by the framework; listed so the client has translations)
    public static readonly ErrorDefinition ValidationFailed = new("VALIDATION_FAILED", BadRequest,
        "One or more fields are invalid (see errors).", "ข้อมูลบางช่องไม่ถูกต้อง (ดูรายละเอียดใน errors)");
    public static readonly ErrorDefinition Unauthorized = new("UNAUTHORIZED", StatusCodes.Status401Unauthorized,
        "Login required or the token has expired.", "กรุณาเข้าสู่ระบบ หรือ token หมดอายุแล้ว");
    public static readonly ErrorDefinition Forbidden = new("FORBIDDEN", StatusCodes.Status403Forbidden,
        "You don't have permission for this action.", "คุณไม่มีสิทธิ์ทำรายการนี้");
    public static readonly ErrorDefinition NotFoundDef = new("NOT_FOUND", StatusCodes.Status404NotFound,
        "{entity} was not found.", "ไม่พบ{entity}");
    public static readonly ErrorDefinition TooManyRequestsDef = new("TOO_MANY_REQUESTS", StatusCodes.Status429TooManyRequests,
        "Too many tries from here in a short time. Wait a minute and try again.", "ลองหลายครั้งเกินไปในเวลาสั้น ๆ รอสักครู่แล้วลองใหม่");
    public static readonly ErrorDefinition InternalError = new("INTERNAL_ERROR", StatusCodes.Status500InternalServerError,
        "An unexpected error occurred.", "เกิดข้อผิดพลาดที่ไม่คาดคิด");

    // ------------------------------------------------------------ concurrency
    public static readonly ErrorDefinition VersionMismatchDef = new("VERSION_MISMATCH", StatusCodes.Status412PreconditionFailed,
        "The record was changed after you loaded it (your version {expectedVersion}, now {currentVersion}). Load it again and redo your changes.",
        "ข้อมูลถูกแก้ไขหลังจากที่คุณเปิดดู (เวอร์ชันของคุณ {expectedVersion} ปัจจุบัน {currentVersion}) ให้โหลดข้อมูลใหม่แล้วแก้ไขอีกครั้ง");
    public static readonly ErrorDefinition ConcurrentUpdateDef = new("CONCURRENT_UPDATE", StatusCodes.Status409Conflict,
        "Someone else changed the same record at the same moment, so nothing was saved. Load it again and retry.",
        "มีผู้อื่นแก้ไขข้อมูลเดียวกันในเวลาเดียวกัน จึงยังไม่ได้บันทึก ให้โหลดข้อมูลใหม่แล้วลองอีกครั้ง");
    public static readonly ErrorDefinition IfMatchInvalidDef = new("IF_MATCH_INVALID", BadRequest,
        "If-Match must be the version of the record, for example \"{example}\" (got {value}).",
        "If-Match ต้องเป็นเลขเวอร์ชันของข้อมูล เช่น \"{example}\" (ได้รับ {value})");
    public static readonly ErrorDefinition IfMatchRequiredDef = new("IF_MATCH_REQUIRED", StatusCodes.Status428PreconditionRequired,
        "Send the version you loaded in If-Match.", "ต้องส่งเวอร์ชันของข้อมูลที่โหลดไว้ใน If-Match");

    public static ApiException Create(ErrorDefinition definition, params (string Name, object? Value)[] args) =>
        new(definition, args.ToDictionary(a => a.Name, a => a.Value));

    public static ApiException NotFound(string entity) => Create(NotFoundDef, ("entity", entity));
    public static ApiException ForbiddenError() => Create(Forbidden);
    public static ApiException TooManyRequests() => Create(TooManyRequestsDef);
    public static ApiException VersionMismatch(uint expected, uint current) =>
        Create(VersionMismatchDef, ("expectedVersion", expected), ("currentVersion", current));
    public static ApiException ConcurrentUpdate() => Create(ConcurrentUpdateDef);
    public static ApiException IfMatchInvalid(string value) => Create(IfMatchInvalidDef, ("example", "3"), ("value", value));
    public static ApiException IfMatchRequired() => Create(IfMatchRequiredDef);

    // Every ErrorDefinition a class holds in a public static field, in the order they are written.
    public static IReadOnlyList<ErrorDefinition> DefinedIn(Type type) => type
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(ErrorDefinition))
        .Select(f => (ErrorDefinition)f.GetValue(null)!)
        .ToList();

    // The whole catalog: the common errors, then the features'.
    public static IReadOnlyList<ErrorDefinition> CatalogWith(Type apiErrors) =>
        [.. DefinedIn(typeof(CommonErrors)), .. DefinedIn(apiErrors)];
}
