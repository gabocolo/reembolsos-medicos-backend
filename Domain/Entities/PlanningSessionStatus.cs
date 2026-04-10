namespace Domain.Entities
{
    public enum PlanningSessionStatus
    {
        Queued,
        QuickSearching,
        QuickSearchDone,
        AwaitingConfirmation,
        DeepSearching,
        AwaitingLinkedInInput,
        AwaitingReview,
        AwaitingFocus,
        GeneratingPortfolio,
        UnderRevision,
        Approved,
        Failed
    }
}
