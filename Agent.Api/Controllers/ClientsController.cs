using Agent.Api.Models;
using Application.AccountPlanning.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agent.Api.Controllers
{
    /// <summary>
    /// CRUD de clientes (empresas target) para Account Planning.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/clients")]
    public class ClientsController : ControllerBase
    {
        private readonly IClientService _clientService;
        private readonly ILogger<ClientsController> _logger;

        public ClientsController(IClientService clientService, ILogger<ClientsController> logger)
        {
            _clientService = clientService;
            _logger = logger;
        }

        // ─── GET /api/clients ─────────────────────────────────────────────────────

        [HttpGet]
        [ProducesResponseType(typeof(List<ClientResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll([FromQuery] string? userId, CancellationToken ct)
        {
            var clients = await _clientService.GetAllAsync(userId, ct);
            return Ok(clients.Select(ToResponse));
        }

        // ─── GET /api/clients/{id} ────────────────────────────────────────────────

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var client = await _clientService.GetByIdAsync(id, ct);
            if (client == null) return NotFound();
            return Ok(ToResponse(client));
        }

        // ─── POST /api/clients ────────────────────────────────────────────────────

        [HttpPost]
        [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] CreateClientRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // TODO: extraer userId del JWT cuando auth esté implementada
            var userId = "mock-user";

            var client = new Client
            {
                Name = request.Name,
                Industry = request.Industry,
                Country = request.Country,
                Website = request.Website,
                Description = request.Description,
                LinkedInUrl = request.LinkedInUrl,
                CreatedByUserId = userId
            };

            var created = await _clientService.CreateAsync(client, ct);

            _logger.LogInformation("[ClientsController] Cliente creado. Id={Id}", created.Id);

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToResponse(created));
        }

        // ─── PUT /api/clients/{id} ────────────────────────────────────────────────

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClientRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var client = new Client
                {
                    Id = id,
                    Name = request.Name,
                    Industry = request.Industry,
                    Country = request.Country,
                    Website = request.Website,
                    Description = request.Description,
                    LinkedInUrl = request.LinkedInUrl
                };

                var updated = await _clientService.UpdateAsync(client, ct);
                return Ok(ToResponse(updated));
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        // ─── DELETE /api/clients/{id} ─────────────────────────────────────────────

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var deleted = await _clientService.DeleteAsync(id, ct);
            if (!deleted) return NotFound();
            return NoContent();
        }

        // ─── Mapper ───────────────────────────────────────────────────────────────

        private static ClientResponse ToResponse(Client client) => new()
        {
            Id              = client.Id,
            Name            = client.Name,
            Industry        = client.Industry,
            Country         = client.Country,
            Website         = client.Website,
            Description     = client.Description,
            LinkedInUrl     = client.LinkedInUrl,
            CreatedByUserId = client.CreatedByUserId,
            CreatedAt       = client.CreatedAt,
            UpdatedAt       = client.UpdatedAt
        };
    }
}
