using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Reembolsos.Application.Validators;

namespace Reembolsos.Application.Extensions;

/// <summary>
/// Extensiones de IServiceCollection para registrar los servicios de la capa Application.
/// ADR-P001: FluentValidation registrado via assembly scanning.
/// NOTA: Los validadores que reciben parámetros de contexto (ActualizarAseguradoValidator,
/// CambiarEstadoReembolsoValidator, CambiarEstadoPolizaValidator) se instancian directamente
/// en los handlers con new, ya que requieren parámetros de runtime (documento, reembolsoId, estadoActual).
/// Los repositorios (IAseguradoRepository, IReembolsoRepository) se registran en Infrastructure.
/// </summary>
public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Registra todos los validators del assembly Application mediante escaneo
        // (RadicarReembolsoValidator y CrearAseguradoValidator se resuelven vía DI)
        services.AddValidatorsFromAssemblyContaining<RadicarReembolsoValidator>();

        return services;
    }
}
