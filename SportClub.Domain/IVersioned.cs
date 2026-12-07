namespace SportClub.Domain;

// A row that can be edited by two people at once. Version is the `version` column: the
// DbContext adds 1 on every save and saves only while the row still has the version it was
// loaded with (MySQL has no xmin, so the column is our own). Clients send it back in If-Match.
public interface IVersioned
{
    uint Version { get; set; }
}

// created_at / updated_at, set by the DbContext on save (UTC).
public interface ITimestamped
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}
