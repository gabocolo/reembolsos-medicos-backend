using System.Text.RegularExpressions;
using Reembolsos.Domain.Exceptions;

namespace Reembolsos.Domain.ValueObjects;

/// <summary>
/// Value object que representa la entidad de salud que prestó el servicio médico.
/// Clasificación ADR-006: Interno — uso interno.
/// </summary>
public record Prestador
{
    private static readonly Regex NitRegex = new(@"^\d{9,10}$", RegexOptions.Compiled);

    /// <summary>NIT del prestador (9-10 dígitos). RN-R05.</summary>
    public string Nit { get; }

    /// <summary>Nombre del prestador (clínica, laboratorio, médico).</summary>
    public string Nombre { get; }

    // Constructor privado — fuerza el uso del factory method Create()
    private Prestador(string nit, string nombre)
    {
        Nit = nit;
        Nombre = nombre;
    }

    /// <summary>
    /// Crea un Prestador validando el NIT y el nombre.
    /// </summary>
    /// <param name="nit">NIT del prestador — debe tener 9 o 10 dígitos (RN-R05).</param>
    /// <param name="nombre">Nombre del prestador — no puede estar vacío.</param>
    /// <exception cref="DomainException">Si el NIT es inválido o el nombre está vacío.</exception>
    public static Prestador Create(string nit, string nombre)
    {
        if (string.IsNullOrWhiteSpace(nit) || !NitRegex.IsMatch(nit.Trim()))
            throw new DomainException($"El NIT del prestador es inválido. Debe tener 9 o 10 dígitos numéricos. Valor recibido: '{nit}'.");

        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre del prestador no puede estar vacío.");

        return new Prestador(nit.Trim(), nombre.Trim());
    }
}
