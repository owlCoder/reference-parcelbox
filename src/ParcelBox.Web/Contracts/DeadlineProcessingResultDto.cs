namespace ParcelBox.Web.Contracts;

public sealed class DeadlineProcessingResultDto
{
    public int RemindersSent { get; set; }
    public int RemindersFailed { get; set; }
    public int ParcelsExpired { get; set; }
    public int ExpiryNoticesFailed { get; set; }
}
