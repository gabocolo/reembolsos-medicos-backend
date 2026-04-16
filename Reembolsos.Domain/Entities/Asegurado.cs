using Reembolsos.Domain.Enums;

namespace Reembolsos.Domain.Entities;

/// <summary>
/// Agregado raíz que representa a la persona natural titular de una póliza de salud.
/// Clasificación DLP: múltiples atributos PII — ver ADR-006 y L1 sección 7.1.
/// RN-A06: Documento y TipoDocumento son inmutables post-creación.
/// </summary>
public class Asegurado
{
    public int Id { get; private set; }

    /// <summary>Tipo de documento de identidad. Inmutable post-creación (RN-A06).</summary>
    public TipoDocumento TipoDocumento { get; private set; }

    /// <summary>Número de documento. Inmutable post-creación (RN-A06). PII — masking en logs.</summary>
    public string Documento { get; private set; }

    /// <summary>Nombre completo del asegurado. PII — masking en logs.</summary>
    public string Nombre { get; private set; }

    /// <summary>Fecha de nacimiento. PII — no registrar en logs.</summary>
    public DateOnly FechaNacimiento { get; private set; }

    /// <summary>Género. PII — no registrar en logs.</summary>
    public Genero Genero { get; private set; }

    /// <summary>Email de contacto. PII — masking en logs.</summary>
    public string Email { get; private set; }

    /// <summary>Teléfono de contacto. PII — masking en logs.</summary>
    public string Telefono { get; private set; }

    /// <summary>Póliza de salud asociada al asegurado.</summary>
    public Poliza Poliza { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public Asegurado(
        TipoDocumento tipoDocumento,
        string documento,
        string nombre,
        DateOnly fechaNacimiento,
        Genero genero,
        string email,
        string telefono,
        Poliza poliza)
    {
        TipoDocumento = tipoDocumento;
        Documento = documento;
        Nombre = nombre;
        FechaNacimiento = fechaNacimiento;
        Genero = genero;
        Email = email;
        Telefono = telefono;
        Poliza = poliza;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    // Constructor sin parámetros para EF Core
    private Asegurado()
    {
        Documento = string.Empty;
        Nombre = string.Empty;
        Email = string.Empty;
        Telefono = string.Empty;
        Poliza = null!;
    }

    /// <summary>
    /// Actualiza los datos editables del asegurado.
    /// RN-A06: no permite modificar Documento ni TipoDocumento.
    /// </summary>
    public void Actualizar(
        string nombre,
        DateOnly fechaNacimiento,
        Genero genero,
        string email,
        string telefono,
        Plan plan,
        int periodoCarenciaDias,
        decimal deducibleAnual,
        decimal topeAnual,
        int copagoPorcentaje,
        string? preexistencias)
    {
        Nombre = nombre;
        FechaNacimiento = fechaNacimiento;
        Genero = genero;
        Email = email;
        Telefono = telefono;
        // Actualizar campos de póliza excepto estado (se hace mediante CambiarEstadoPoliza)
        Poliza = new Poliza(
            Poliza.NumeroPoliza,
            plan,
            Poliza.Estado,
            Poliza.FechaInicio,
            Poliza.FechaFin,
            Poliza.FechaSuspension,
            periodoCarenciaDias,
            deducibleAnual,
            Poliza.DeducibleConsumido,
            topeAnual,
            Poliza.ReembolsadoAnual,
            copagoPorcentaje,
            preexistencias,
            Poliza.MotivoEstado);
        UpdatedAt = DateTime.UtcNow;
    }
}
