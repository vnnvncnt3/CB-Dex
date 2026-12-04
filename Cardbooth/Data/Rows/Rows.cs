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

[Table("card_categories")]
public class CardCategoryRow : BaseModel
{
    [PrimaryKey("id", true)] public string Id { get; set; } = string.Empty;
    [Column("vendor_id", nullValueHandling: JsonIgnoreCondition.WhenWritingNull)] public Guid? VendorId { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("sort_order")] public int SortOrder { get; set; } = 1000;
    [Column("is_holiday_gated")] public bool IsHolidayGated { get; set; }
}

[Table("card_designs")]
public class CardDesignRow : BaseModel
{
    [PrimaryKey("id", true)] public string Id { get; set; } = string.Empty;
    [Column("vendor_id", nullValueHandling: JsonIgnoreCondition.WhenWritingNull)] public Guid? VendorId { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("category")] public string Category { get; set; } = "pokemon_type";
    [Column("palette_key")] public string PaletteKey { get; set; } = "fire";
    [Column("icon_key")] public string IconKey { get; set; } = "fire";
    [Column("hp")] public int Hp { get; set; } = 240;
    [Column("description")] public string? Description { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("custom_header_hex")] public string? CustomHeaderHex { get; set; }
    [Column("custom_frame_hex")] public string? CustomFrameHex { get; set; }
    [Column("custom_surface_hex")] public string? CustomSurfaceHex { get; set; }
    [Column("icon_data_url")] public string? IconDataUrl { get; set; }
    [Column("sort_order", ignoreOnInsert: true, ignoreOnUpdate: true)] public int SortOrder { get; set; }
    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)] public string? CreatedAt { get; set; }
}

[Table("booking_requests")]
public class BookingDesignRow : BaseModel
{
    [Column("card_design_id")] public string CardDesignId { get; set; } = string.Empty;
}

[Table("site_settings")]
public class SiteSettingsRow : BaseModel
{
    [PrimaryKey("vendor_id")] public Guid VendorId { get; set; }
    [Column("christmas_mode")] public bool ChristmasMode { get; set; } = true;
    [Column("weekday_open_time")] public string WeekdayOpenTime { get; set; } = "10:00:00";
    [Column("weekday_close_time")] public string WeekdayCloseTime { get; set; } = "22:00:00";
    [Column("sunday_open_time")] public string SundayOpenTime { get; set; } = "10:00:00";
    [Column("sunday_close_time")] public string SundayCloseTime { get; set; } = "21:00:00";
}

[Table("site_settings")]
public class SiteSettingsBasicRow : BaseModel
{
    [PrimaryKey("vendor_id")] public Guid VendorId { get; set; }
    [Column("christmas_mode")] public bool ChristmasMode { get; set; } = true;
}

[Table("custom_date_hours")]
public class CustomDateHoursRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("vendor_id", nullValueHandling: JsonIgnoreCondition.WhenWritingNull)] public Guid? VendorId { get; set; }
    [Column("target_date")] public string TargetDate { get; set; } = string.Empty;
    [Column("open_time")] public string OpenTime { get; set; } = string.Empty;
    [Column("close_time")] public string CloseTime { get; set; } = string.Empty;
    [Column("note")] public string? Note { get; set; }
}

[Table("vendor_notifications")]
public class VendorNotificationRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("vendor_id")] public Guid VendorId { get; set; }
    [Column("kind")] public string Kind { get; set; } = string.Empty;
    [Column("title")] public string Title { get; set; } = string.Empty;
    [Column("body")] public string Body { get; set; } = string.Empty;
    [Column("request_id")] public Guid? RequestId { get; set; }
    [Column("event_date")] public string? EventDate { get; set; }
    [Column("created_at")] public string CreatedAt { get; set; } = string.Empty;
    [Column("read_at")] public string? ReadAt { get; set; }
}