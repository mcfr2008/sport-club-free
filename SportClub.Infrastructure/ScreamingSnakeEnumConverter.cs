using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SportClub.Infrastructure;

// Enums use the same SNAKE_CASE names in the database, API JSON and docs.
public class ScreamingSnakeEnumConverter<TEnum> : ValueConverter<TEnum, string> where TEnum : struct, Enum
{
    public ScreamingSnakeEnumConverter()
        : base(v => ToDatabase(v), v => FromDatabase(v))
    {
    }

    private static readonly Dictionary<TEnum, string> ToName =
        Enum.GetValues<TEnum>().ToDictionary(v => v, v => JsonNamingPolicy.SnakeCaseUpper.ConvertName(v.ToString()));

    private static readonly Dictionary<string, TEnum> FromName = ToName.ToDictionary(p => p.Value, p => p.Key);

    private static string ToDatabase(TEnum value) => ToName[value];

    private static TEnum FromDatabase(string value) => FromName[value];
}
