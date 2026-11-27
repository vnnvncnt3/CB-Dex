namespace Cardbooth.Client.Models;

public class BlockedDate
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public string Reason { get; set; } = string.Empty;
    public BlockSource Source { get; set; }
    public Guid? BookingRequestId { get; set; }
}
