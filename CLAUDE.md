# CLAUDE.md — tns-agents-orchestrator-be
# Ver reglas globales en: ../CLAUDE.md
# Ver contratos en: ../tns-agents-docs/contracts/api-contracts.md y ../tns-agents-docs/contracts/shared-types.md
# Ver arquitectura en: ../tns-agents-docs/architecture/ARCHITECTURE.md
# Ver specs en: ../tns-agents-docs/specs/INDEX.md
# Ver ADRs en: ../tns-agents-docs/adrs/INDEX.md

## Stack especifico
- .NET 10.0 | Semantic Kernel 1.73.0 | Serilog 10.0.0 | Swashbuckle 10.1.5
- ADO.NET raw — SqlClient 4.9.1 (ADR-002)
- Qdrant.Client 1.12.0 | Microsoft.TeamFoundationServer.Client 19.225.2
- LLM: Anthropic claude-haiku-4-5-20251001 (via AnthropicChatCompletionService — wrapper custom de IChatCompletionService) | Embeddings: text-embedding-ada-002

## Patron de este repo
Clean Architecture sin CQRS (ADR-001). Capas: Domain → Application → Infrastructure → EntryPoints.
Dos APIs (ADR-009): EntryPoints.Web (:7292 agentes+SSE) y Agent.Api (:7018 datos transaccionales).
Worker como background service independiente (ADR-004).

## Convenciones especificas del backend
- Clases: `*Controller`, `*Service`, `*Repository`, `*Runner`, `*Plugin`, `*Handler`, `*Config`, `*Dto`
- Métodos async: siempre sufijo `Async`. Queries: `Get*/Find*/Search*`. Mutaciones: `Add*/Update*/Delete*`
- DI: todo Singleton via extension methods en `Infrastructure/DependencyInjection/`
- Prompts de agentes: archivos `.txt` como embedded resources en `Application/Agents/{Agent}/Prompts/`
- Idioma: código en inglés, comentarios en español

## Restricciones importantes
- NO lógica de negocio en Controllers — solo mapeo HTTP ↔ Domain y orquestación
- NO acceso a base de datos fuera de `Infrastructure/Persistence/`
- NO secrets hardcodeados — van en appsettings (migrar a user-secrets o Key Vault)
- NO Entity Framework — se usa ADO.NET raw con queries parametrizadas (ADR-002)
- NO referenciar Infrastructure desde Domain ni Application (salvo DI en Program.cs)
- Agentes nuevos DEBEN heredar de `BaseAgentRunner` o `BaseConversationalAgentRunner`

## Para agregar un nuevo endpoint
1. Define el contrato en `../tns-agents-docs/contracts/api-contracts.md` PRIMERO
2. Crea el DTO en `EntryPoints.Web/Models/` o `Agent.Api/Models/`
3. Crea/actualiza la interfaz en `Domain/Interfaces/`
4. Implementa el servicio en `Application/` o repositorio en `Infrastructure/Persistence/`
5. Agrega el controller action en el entry point correspondiente
6. Tests: [NO HAY proyecto de tests — pendiente crear]
7. Actualiza el spec al terminar

## Auth — variables de entorno requeridas para correr localmente

Agent.Api y EntryPoints.Web requieren secrets que NUNCA van en archivos. Pasar como env vars:

```bash
# Agent.Api (:7018)
GitHub__ClientId="<client-id>" \
GitHub__ClientSecret="<client-secret>" \
Jwt__Secret="<256-bit-hex>" \
Infrastructure__SqlConnectionString="Server=.\SQLEXPRESS;Database=AgentsDb;Trusted_Connection=True;TrustServerCertificate=True;" \
Infrastructure__OpenAiApiKey="<anthropic-api-key>" \
Infrastructure__OpenAiModel="claude-haiku-4-5-20251001" \
dotnet run --project Agent.Api --launch-profile https

# EntryPoints.Web (:7292) — mismo Jwt__Secret que Agent.Api
Jwt__Secret="<256-bit-hex>" \
Infrastructure__SqlConnectionString="..." \
Infrastructure__OpenAiApiKey="<anthropic-api-key>" \
Infrastructure__OpenAiModel="claude-haiku-4-5-20251001" \
dotnet run --project EntryPoints.Web --launch-profile https
```

Arrancar EntryPoints.Web DESPUÉS de que Agent.Api termine de compilar (evita conflicto de DLLs).

## Setup de GitHub OAuth (por desarrollador)

Cada desarrollador necesita su propia GitHub OAuth App:

1. Ve a https://github.com/settings/developers → **OAuth Apps** → **New OAuth App**
2. Configura:
   - **Homepage URL:** `http://localhost:4200`
   - **Authorization callback URL:** `https://localhost:7018/api/auth/github/callback`
3. Copia `.env.example` y renómbralo a `.env`
4. Llena `GitHub__ClientId` y `GitHub__ClientSecret` con los valores de tu app
5. El `.env` ya está en `.gitignore` — nunca lo subas al repo

## Comandos de este repo
```
dotnet run --project EntryPoints.Web --launch-profile https   # API agentes+SSE (https:7292)
dotnet run --project Agent.Api --launch-profile https         # API transaccional (https:7018)
dotnet run --project Worker                                   # Background worker
dotnet build                                                  # Build toda la solución
dotnet restore                                                # Restore NuGet packages
```
