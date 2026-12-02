using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Cardbooth.Data.Rows;

[Table("booking_requests")]
public class BookingRequestRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("reference_code")] public string ReferenceCode { get; set; } = string.Empty;
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("organization")] public string Organization { get; set; } = string.Empty;
    [Column("contact_number")] public string ContactNumber { get; set; } = string.Empty;
    [Column("event_date")] public string EventDate { get; set; } = string.Empty;
    [Column("start_time")] public string StartTime { get; set; } = string.Empty;
    [Column("end_time")] public string EndTime { get; set; } = string.Empty;
    [Column("venue")] public string Venue { get; set; } = string.Empty;
    [Column("card_design_id")] public string CardDesignId { get; set; } = string.Empty;
    [Column("notes")] public string? Notes { get; set; }
    [Column("status")] public string Status { get; set; } = "pending";
    [Column("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

[Table("blocked_dates")]
public class BlockedDateRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("blocked_date")] public string BlockedDate { get; set; } = string.Empty;
    [Column("reason")] public string Reason { get; set; } = string.Empty;
    [Column("source")] public string Source { get; set; } = string.Empty;
    [Column("booking_request_id")] public Guid? BookingRequestId { get; set; }
}

[Table("vendor_members")]
public class VendorMemberRow : BaseModel
{
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("vendor_id")] public Guid VendorId { get; set; }
}

// Plain shapes returned by our SQL functions (not tables)
public class SubmitResultDto
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
    [JsonPropertyName("reference_code")] public string ReferenceCode { get; set; } = string.Empty;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}

public class LookupRowDto
{
    [JsonPropertyName("reference_code")] public string ReferenceCode { get; set; } = string.Empty;
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("organization")] public string Organization { get; set; } = string.Empty;
    [JsonPropertyName("contact_masked")] public string ContactMasked { get; set; } = string.Empty;
    [JsonPropertyName("event_date")] public string EventDate { get; set; } = string.Empty;
    [JsonPropertyName("start_time")] public string StartTime { get; set; } = string.Empty;
    [JsonPropertyName("end_time")] public string EndTime { get; set; } = string.Empty;
    [JsonPropertyName("venue")] public string Venue { get; set; } = string.Empty;
    [JsonPropertyName("card_design_id")] public string CardDesignId { get; set; } = string.Empty;
    [JsonPropertyName("notes")] public string? Notes { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = "pending";
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = string.Empty;
}