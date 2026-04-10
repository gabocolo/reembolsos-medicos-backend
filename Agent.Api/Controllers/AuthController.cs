using Agent.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Agent.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IConfiguration config,
            IHttpClientFactory httpClientFactory,
            ILogger<AuthController> logger)
        {
            _config = config;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>
        /// Redirige al usuario a la página de autorización de GitHub.
        /// </summary>
        [HttpGet("github/login")]
        public IActionResult Login()
        {
            var clientId = _config["GitHub:ClientId"]
                ?? throw new InvalidOperationException("Configura 'GitHub:ClientId'.");

            var githubAuthUrl = $"https://github.com/login/oauth/authorize" +
                                $"?client_id={clientId}" +
                                $"&scope=read:user,user:email";

            return Redirect(githubAuthUrl);
        }

        /// <summary>
        /// GitHub redirige aquí con un code. El backend lo intercambia por un
        /// access_token, valida el usuario y emite un JWT propio.
        /// Luego redirige al frontend con el token en el query string.
        /// </summary>
        [HttpGet("github/callback")]
        public async Task<IActionResult> Callback([FromQuery] string code, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Falta el parámetro 'code' de GitHub.");

            var clientId     = _config["GitHub:ClientId"]     ?? throw new InvalidOperationException("Configura 'GitHub:ClientId'.");
            var clientSecret = _config["GitHub:ClientSecret"] ?? throw new InvalidOperationException("Configura 'GitHub:ClientSecret'.");
            var frontendUrl  = _config["Cors:AllowedOrigins:0"] ?? "http://localhost:4200";

            // 1. Intercambiar code → access_token
            var accessToken = await ExchangeCodeForTokenAsync(clientId, clientSecret, code, ct);
            if (string.IsNullOrEmpty(accessToken))
            {
                _logger.LogWarning("[Auth] GitHub no devolvió access_token para el code recibido.");
                return Redirect($"{frontendUrl}/auth/callback?error=github_token_failed");
            }

            // 2. Obtener datos del usuario de GitHub
            var githubUser = await GetGitHubUserAsync(accessToken, ct);
            if (githubUser is null)
            {
                _logger.LogWarning("[Auth] No se pudo obtener el usuario de GitHub.");
                return Redirect($"{frontendUrl}/auth/callback?error=github_user_failed");
            }

            // 3. Emitir JWT propio
            var jwt = BuildJwt(githubUser);

            _logger.LogInformation("[Auth] Login exitoso para GitHub user {Login} (id={Id})", githubUser.Login, githubUser.Id);

            // 4. Redirigir al frontend con el token
            return Redirect($"{frontendUrl}/auth/callback?token={Uri.EscapeDataString(jwt)}");
        }

        // ── Helpers privados ────────────────────────────────────────────────────

        private async Task<string?> ExchangeCodeForTokenAsync(
            string clientId, string clientSecret, string code, CancellationToken ct)
        {
            var client = _httpClientFactory.CreateClient("GitHub");

            var payload = new
            {
                client_id     = clientId,
                client_secret = clientSecret,
                code
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Add("Accept", "application/json");

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            return doc.RootElement.TryGetProperty("access_token", out var token)
                ? token.GetString()
                : null;
        }

        private async Task<GitHubUserResponse?> GetGitHubUserAsync(string accessToken, CancellationToken ct)
        {
            var client = _httpClientFactory.CreateClient("GitHub");

            using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
            request.Headers.Add("Authorization", $"Bearer {accessToken}");
            request.Headers.Add("Accept", "application/json");

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<GitHubUserResponse>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });
        }

        private string BuildJwt(GitHubUserResponse user)
        {
            var secret  = _config["Jwt:Secret"]   ?? throw new InvalidOperationException("Configura 'Jwt:Secret'.");
            var issuer   = _config["Jwt:Issuer"]   ?? "tns-agents";
            var audience = _config["Jwt:Audience"] ?? "tns-agents-fe";
            var expiryMinutes = int.TryParse(_config["Jwt:ExpiryMinutes"], out var m) ? m : 480;

            var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim("github_login", user.Login),
                new Claim("name",         user.Name ?? user.Login),
            };

            var token = new JwtSecurityToken(
                issuer:             issuer,
                audience:           audience,
                claims:             claims,
                expires:            DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
