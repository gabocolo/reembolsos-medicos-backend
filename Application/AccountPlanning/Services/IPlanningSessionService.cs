using Domain.Entities;

namespace Application.AccountPlanning.Services
{
    public interface IPlanningSessionService
    {
        Task<PlanningSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<PlanningSession>> GetByClientIdAsync(Guid clientId, CancellationToken ct = default);
        Task<List<PlanningSession>> GetByUserIdAsync(string userId, CancellationToken ct = default);

        /// <summary>
        /// Crea una nueva sesión de planning para un cliente.
        /// </summary>
        Task<PlanningSession> CreateAsync(Guid clientId, string userId, string? language = null, CancellationToken ct = default);

        /// <summary>
        /// Transiciona Queued → QuickSearching. Se llama antes de invocar el QuickResearchAgent.
        /// </summary>
        Task<PlanningSession> StartQuickSearchAsync(Guid sessionId, string? userIntent = null, CancellationToken ct = default);

        /// <summary>
        /// Transiciona QuickSearching → AwaitingConfirmation. Guarda el resumen del quick search.
        /// </summary>
        Task<PlanningSession> CompleteQuickSearchAsync(Guid sessionId, string quickSearchSummary, CancellationToken ct = default);

        /// <summary>
        /// El comercial rechaza el resultado del QuickSearch. Regresa a Queued para reiniciar conversación.
        /// </summary>
        Task<PlanningSession> RejectQuickSearchAsync(Guid sessionId, CancellationToken ct = default);

        /// <summary>
        /// El comercial confirma el cliente después del QuickSearch.
        /// Encola el job de DeepResearch y transiciona a DeepSearching.
        /// </summary>
        Task<(PlanningSession Session, BackgroundJob Job)> ConfirmClientAsync(Guid sessionId, CancellationToken ct = default);

        /// <summary>
        /// El comercial pega datos de LinkedIn manualmente (fallback).
        /// Reanuda el DeepSearch.
        /// </summary>
        Task<PlanningSession> SubmitLinkedInDataAsync(Guid sessionId, string linkedInData, CancellationToken ct = default);

        /// <summary>
        /// El comercial define el enfoque (tipo empresa + rol interlocutor).
        /// Encola el job de PortfolioGeneration.
        /// </summary>
        Task<(PlanningSession Session, BackgroundJob Job)> SetFocusAsync(
            Guid sessionId, string companyType, string contactRole, CancellationToken ct = default);

        /// <summary>
        /// El comercial aprueba el planning.
        /// </summary>
        Task<PlanningSession> ApproveAsync(Guid sessionId, CancellationToken ct = default);

        /// <summary>
        /// El comercial pide regenerar el portafolio (otro idioma/enfoque).
        /// </summary>
        Task<(PlanningSession Session, BackgroundJob Job)> RegeneratePortfolioAsync(
            Guid sessionId, string? language = null, CancellationToken ct = default);

        /// <summary>
        /// Reintento manual de un job fallido.
        /// </summary>
        Task<(PlanningSession Session, BackgroundJob Job)> RetryAsync(Guid sessionId, CancellationToken ct = default);
    }
}
