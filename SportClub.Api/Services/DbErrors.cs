using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace SportClub.Api.Services;

public static class DbErrors
{
    // The save broke the unique index `index` (MySQL error 1062, "Duplicate entry ... for key
    // 'users.ux_users_username'"). Services check first and give a friendly error; this catches
    // the two requests that both passed the check at the same moment.
    public static bool IsUniqueViolation(this DbUpdateException exception, string index) =>
        exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } mysql
        && mysql.Message.Contains($".{index}'", StringComparison.Ordinal);
}
