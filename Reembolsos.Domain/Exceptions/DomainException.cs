using Reembolsos.Domain.Enums;

namespace Reembolsos.Domain.Exceptions;

/// <summary>
/// Excepción base para violaciones de reglas de negocio del dominio.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }

    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Excepción lanzada cuando se intenta una transición de estado no permitida (RN-R08).
/// </summary>
public class InvalidStateTransitionException : DomainException
{
    /// <summary>Estado actual del reembolso antes de la transición intentada.</summary>
    public string EstadoActual { get; }

    /// <summary>Estado destino al que se intentó transicionar.</summary>
    public string EstadoDestino { get; }

    public InvalidStateTransitionException(string estadoActual, string estadoDestino)
        : base($"Transición inválida: no se puede pasar de '{estadoActual}' a '{estadoDestino}'.")
    {
        EstadoActual = estadoActual;
        EstadoDestino = estadoDestino;
    }
}
