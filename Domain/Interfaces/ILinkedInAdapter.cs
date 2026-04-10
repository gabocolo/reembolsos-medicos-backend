namespace Domain.Interfaces
{
    /// <summary>
    /// Intento de obtener datos de LinkedIn.
    /// Si falla (bloqueo, rate limit, sin API), retorna null
    /// y el flujo pasa a AwaitingLinkedInInput (carga manual).
    /// </summary>
    public interface ILinkedInAdapter
    {
        /// <summary>
        /// Intenta obtener perfil de LinkedIn. Retorna null si no es posible.
        /// </summary>
        Task<LinkedInProfile?> TryGetProfileAsync(string companyName, CancellationToken ct = default);
    }

    public record LinkedInProfile(
        string CompanyName,
        string? Industry,
        string? Headquarters,
        string? EmployeeCount,
        string? Description,
        string? Website,
        string ProfileUrl
    );
}
