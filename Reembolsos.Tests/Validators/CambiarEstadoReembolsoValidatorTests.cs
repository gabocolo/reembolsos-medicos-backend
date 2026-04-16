using FluentValidation.TestHelper;
using Moq;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Application.Validators;
using Reembolsos.Domain.Enums;
using Xunit;

namespace Reembolsos.Tests.Validators;

/// <summary>
/// Tests unitarios para <see cref="CambiarEstadoReembolsoValidator"/>.
/// Datos sintéticos según ADR-006 (DLP).
/// </summary>
public class CambiarEstadoReembolsoValidatorTests
{
    private readonly Mock<IReembolsoRepository> _repoMock;
    private readonly Guid _reembolsoId;

    public CambiarEstadoReembolsoValidatorTests()
    {
        _repoMock = new Mock<IReembolsoRepository>();
        _reembolsoId = Guid.NewGuid();
    }

    private CambiarEstadoReembolsoValidator BuildValidator() =>
        new(_repoMock.Object, _reembolsoId);

    [Fact]
    public async Task TransicionValida_ShouldPass()
    {
        // GIVEN estado actual RADICADO → transición válida a EN_REVISION_DOCUMENTAL (L1 sección 4.1)
        _repoMock.Setup(r => r.GetEstadoActualAsync(_reembolsoId, default))
            .ReturnsAsync(EstadoReembolso.RADICADO);

        var request = new CambiarEstadoReembolsoRequest(
            NuevoEstado: "EN_REVISION_DOCUMENTAL",
            Responsable: "auditor@sintetico.test",
            MotivoRechazo: null,
            Observacion: null);

        // WHEN se valida
        var result = await BuildValidator().TestValidateAsync(request);

        // THEN no hay errores
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task TransicionInvalida_ShouldFail_RN_R08()
    {
        // GIVEN estado actual RADICADO, intento de pasar directamente a APROBADO (no permitido — RN-R08)
        _repoMock.Setup(r => r.GetEstadoActualAsync(_reembolsoId, default))
            .ReturnsAsync(EstadoReembolso.RADICADO);

        var request = new CambiarEstadoReembolsoRequest(
            NuevoEstado: "APROBADO",
            Responsable: "auditor@sintetico.test",
            MotivoRechazo: null,
            Observacion: null);

        // WHEN se valida
        var result = await BuildValidator().TestValidateAsync(request);

        // THEN error en NuevoEstado con mensaje de transición no permitida
        result.ShouldHaveValidationErrorFor(x => x.NuevoEstado)
            .WithErrorMessage("Transición de estado no permitida (RN-R08).");
    }

    [Fact]
    public async Task RechazoSinMotivo_ShouldFail_RN_R09()
    {
        // GIVEN estado actual EN_AUDITORIA_MEDICA → transición a RECHAZADO_MEDICO sin motivo (RN-R09)
        _repoMock.Setup(r => r.GetEstadoActualAsync(_reembolsoId, default))
            .ReturnsAsync(EstadoReembolso.EN_AUDITORIA_MEDICA);

        var request = new CambiarEstadoReembolsoRequest(
            NuevoEstado: "RECHAZADO_MEDICO",
            Responsable: "medico@sintetico.test",
            MotivoRechazo: null,
            Observacion: null);

        // WHEN se valida
        var result = await BuildValidator().TestValidateAsync(request);

        // THEN error en MotivoRechazo
        result.ShouldHaveValidationErrorFor(x => x.MotivoRechazo);
    }
}
