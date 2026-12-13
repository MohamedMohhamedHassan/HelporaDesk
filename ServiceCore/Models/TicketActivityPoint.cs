namespace ServiceCore.Models
{
    public sealed class TicketActivityPoint
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public int HeightPercent { get; set; }
    }
}
