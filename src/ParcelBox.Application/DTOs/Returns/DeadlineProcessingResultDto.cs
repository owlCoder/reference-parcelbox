namespace ParcelBox.Application.DTOs.Returns;

public sealed class DeadlineProcessingResultDto
{
    public int RemindersSent { get; set; }
    public int RemindersFailed { get; set; }
    public int ParcelsExpired { get; set; }
    public int ExpiryNoticesFailed { get; set; }

    public DeadlineProcessingResultDto()
    {
    }

    public DeadlineProcessingResultDto(int remindersSent, int remindersFailed, int parcelsExpired, int expiryNoticesFailed)
    {
        RemindersSent = remindersSent;
        RemindersFailed = remindersFailed;
        ParcelsExpired = parcelsExpired;
        ExpiryNoticesFailed = expiryNoticesFailed;
    }
}
