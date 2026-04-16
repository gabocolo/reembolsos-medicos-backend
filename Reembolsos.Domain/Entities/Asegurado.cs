using Reembolsos.Domain.Enums;
using Reembolsos.Domain.Events;
using Reembolsos.Domain.Exceptions;
using Reembolsos.Domain.ValueObjects;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Agregado raíz que representa al titular de una póliza de salud.
/// Documento y TipoDocumento son inmutables post-creación (RN-A06).
/// </summary>
public class Asegurado
{
    private readonly List<DomainEvent> _events = new();

    /// <summary>Identificador interno. Clasificación ADR-006: Interno — no exponer externamente.</summary>
    public int Id { get; private set; }

    /// <summary>
    /// Tipo de documento de identidad. Inmutable (RN-A06).
    /// Clasificación ADR-006: Interno.
    /// </summary>
    public TipoDocumento TipoDocumento { get; private set; }

    /// <summary>
    /// Número de documento de identidad. Inmutable (RN-A06).
    /// Clasificación ADR-006: Sensible (PII) — masking en logs (1017***567).
    /// </summary>
    public string Documento { get; private set; } = null!;

    /// <summary>
    /// Nombre completo del asegurado.
    /// Clasificación ADR-006: Sensible (PII) — masking en logs (Mar***pez).
    /// </summary>
    public string Nombre { get; private set; } = null!;

    /// <summary>
    /// Fecha de nacimiento.
    /// Clasificación ADR-006: Sensible (PII) — no registrar en logs.
    /// </summary>
    public DateOnly FechaNacimiento { get; private set; }

    /// <summary>
    /// Género del asegurado.
    /// Clasificación ADR-006: Sensible (PII) — no registrar en logs.
    /// </summary>
    public Genero Genero { get; private set; }

    /// <summary>
    /// Correo electrónico.
    /// Clasificación ADR-006: Sensible (PII) — masking en logs (m***@email.com).
    /// </summary>
    public string Email { get; private set; } = null!;

    /// <summary>
    /// Teléfono de contacto.
    /// Clasificación ADR-006: Sensible (PII) — masking en logs (***4567).
    /// </summary>
    public string Telefono { get; private set; } = null!;

    /// <summary>Póliza de salud del asegurado.</summary>
    public Poliza Poliza { get; private set; } = null!;

    /// <summary>Eventos de dominio pendientes de publicación.</summary>
    public IReadOnlyList<DomainEvent> RaisedEvents => _events.AsReadOnly();

    // Constructor privado — usar el factory method Create()
    private Asegurado() { }

    // Constructor protegido para EF Core
    protected Asegurado(bool _) { }

    /// <summary>
    /// Crea un nuevo asegurado con su póliza.
    /// </summary>
    public static Asegurado Create(
        TipoDocumento tipoDocumento,
        string documento,
        string nombre,
        DateOnly fechaNacimiento,
        Genero genero,
        string email,
        string telefono,
        Poliza poliza)
    {
        return new Asegurado
        {
            TipoDocumento = tipoDocumento,
            Documento = documento,
            Nombre = nombre,
            FechaNacimiento = fechaNacimiento,
            Genero = genero,
            Email = email,
            Telefono = telefono,
            Poliza = poliza
        };
    }

    /// <summary>
    /// Cambia el estado de la póliza del asegurado.
    /// Para reactivación, usar el método <see cref="Reactivar"/>.
    /// </summary>
    /// <param name="nuevoEstado">Estado destino de la póliza.</param>
    /// <param name="motivo">Motivo obligatorio para SUSPENDIDA y CANCELADA (RN-A07).</param>
    /// <param name="tieneReembolsosEnTramite">True si hay reembolsos activos (bloquea cancelación — RN-A08).</param>
    /// <exception cref="DomainException">Si intenta cancelar con reembolsos en trámite.</exception>
    /// <exception cref="InvalidStateTransitionException">Si la transición no está permitida.</exception>
    public void CambiarEstadoPoliza(EstadoPoliza nuevoEstado, string? motivo, bool tieneReembolsosEnTramite)
    {
        // RN-A08: no cancelar si hay reembolsos en trámite
        if (nuevoEstado == EstadoPoliza.CANCELADA && tieneReembolsosEnTramite)
            throw new DomainException("No se puede cancelar la póliza porque el asegurado tiene reembolsos en trámite.");

        // Delega la validación de transición y motivo al value object Poliza
        Poliza = Poliza.CambiarEstado(nuevoEstado, motivo);

        // Emitir evento correspondiente
        switch (nuevoEstado)
        {
            case EstadoPoliza.SUSPENDIDA:
                _events.Add(new PolizaSuspendida(Documento, motivo!));
                break;
            case EstadoPoliza.CANCELADA:
                _events.Add(new PolizaCancelada(Documento, motivo!));
                break;
        }
    }

    /// <summary>
    /// Reactiva la póliza suspendida.
    /// Si la suspensión duró más de 90 días, resetea los contadores (RN-A09).
    /// </summary>
    /// <param name="hoy">Fecha actual para calcular los días de suspensión.</param>
    public void Reactivar(DateOnly hoy)
    {
        var fechaSuspensionAnterior = Poliza.FechaSuspension;
        var deducibleAnt = Poliza.DeducibleConsumido;

        Poliza = Poliza.Reactivar(hoy);

        // Determinar si se resetearon contadores para el evento (RN-A09)
        var diasSuspendida = fechaSuspensionAnterior.HasValue
            ? hoy.DayNumber - fechaSuspensionAnterior.Value.DayNumber
            : 0;

        var contadoresReseteados = diasSuspendida > 90;
        _events.Add(new PolizaReactivada(Documento, contadoresReseteados));
    }

    /// <summary>
    /// Actualiza los datos mutables del asegurado.
    /// Documento y TipoDocumento NO se pueden modificar (RN-A06).
    /// </summary>
    public void ActualizarDatos(
        string nombre,
        DateOnly fechaNacimiento,
        Genero genero,
        string email,
        string telefono)
    {
        Nombre = nombre;
        FechaNacimiento = fechaNacimiento;
        Genero = genero;
        Email = email;
        Telefono = telefono;
    }

    /// <summary>
    /// Limpia los eventos de dominio después de haberlos publicado.
    /// </summary>
    public void ClearRaisedEvents() => _events.Clear();
}
