namespace Domain.Entities
{
    public enum BackgroundJobStatus
    {
        Queued,
        Running,
        Completed,
        Failed,
        Cancelled
    }
}
