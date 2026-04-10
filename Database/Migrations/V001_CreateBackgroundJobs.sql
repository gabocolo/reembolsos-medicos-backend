-- V001_CreateBackgroundJobs.sql
-- Job genérico de background con polling support.
-- El Worker toma jobs con lock optimista; el frontend hace polling de estado.

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'BackgroundJobs')
BEGIN
    CREATE TABLE BackgroundJobs (
        Id              UNIQUEIDENTIFIER    NOT NULL PRIMARY KEY DEFAULT NEWID(),
        JobType         INT                 NOT NULL,   -- 0=QuickResearch, 1=DeepResearch, 2=PortfolioGeneration
        ReferenceId     UNIQUEIDENTIFIER    NOT NULL,   -- FK lógica a la entidad relacionada (ej: PlanningSessionId)
        Status          INT                 NOT NULL DEFAULT 0,  -- 0=Queued, 1=Running, 2=Completed, 3=Failed, 4=Cancelled
        Progress        INT                 NOT NULL DEFAULT 0,  -- 0-100
        CurrentStep     NVARCHAR(200)       NULL,
        ErrorMessage    NVARCHAR(MAX)       NULL,
        LockedBy        NVARCHAR(100)       NULL,       -- ID del worker (lock optimista)
        LockedAt        DATETIME2           NULL,
        CreatedAt       DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),
        StartedAt       DATETIME2           NULL,
        CompletedAt     DATETIME2           NULL
    );

    -- Índice para el Worker: buscar jobs en cola rápidamente
    CREATE INDEX IX_BackgroundJobs_Status_JobType
        ON BackgroundJobs (Status, JobType)
        WHERE Status = 0; -- Solo Queued

    -- Índice para el frontend: buscar jobs por entidad relacionada
    CREATE INDEX IX_BackgroundJobs_ReferenceId
        ON BackgroundJobs (ReferenceId);
END
GO
