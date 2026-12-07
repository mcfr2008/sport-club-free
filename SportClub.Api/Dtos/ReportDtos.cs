using System.ComponentModel.DataAnnotations;

namespace SportClub.Api.Dtos;

public enum ReportGroupBy
{
    Day,
    Field
}

public class ReportQuery
{
    [Required]
    public Guid? VenueId { get; set; }

    // The venue's local dates, both included.
    [Required]
    public DateOnly? From { get; set; }

    [Required]
    public DateOnly? To { get; set; }

    public ReportGroupBy GroupBy { get; set; } = ReportGroupBy.Day;
}

// Key: the date (yyyy-MM-dd) or the field id. Gross: payments received; Refunds: refunds paid out;
// Net = Gross - Refunds.
public record RevenueRow(string Key, string Label, int Payments, decimal Gross, decimal Refunds, decimal Net);

public record RevenueReport(DateOnly From, DateOnly To, ReportGroupBy GroupBy, IReadOnlyList<RevenueRow> Rows, RevenueRow Total);

// Rate: booked minutes as a percent of open minutes. Blocked: maintenance, events and matches.
public record UtilizationRow(string Key, string Label, int OpenMinutes, int BookedMinutes, int BlockedMinutes, decimal Rate);

public record UtilizationReport(DateOnly From, DateOnly To, ReportGroupBy GroupBy, IReadOnlyList<UtilizationRow> Rows, UtilizationRow Total);

