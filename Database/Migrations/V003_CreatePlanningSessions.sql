-- V003_CreatePlanningSessions.sql
-- Sesión de Account Planning con máquina de estados.

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PlanningSessions')
BEGIN
    CREATE TABLE PlanningSessions (
        Id                      UNIQUEIDENTIFIER    NOT NULL PRIMARY KEY DEFAULT NEWID(),
        ClientId                UNIQUEIDENTIFIER    NOT NULL,
        Status                  INT                 NOT NULL DEFAULT 0,  -- PlanningSessionStatus enum
        ConversationSessionId   UNIQUEIDENTIFIER    NOT NULL,           -- SessionId para el chat con agentes
        UserIntent              NVARCHAR(MAX)       NULL,
        QuickSearchSummary      NVARCHAR(MAX)       NULL,
        FocusCompanyType        NVARCHAR(100)       NULL,
        FocusContactRole        NVARCHAR(100)       NULL,
        Language                NVARCHAR(10)        NOT NULL DEFAULT 'es',
        LinkedInManualData      NVARCHAR(MAX)       NULL,
        CreatedByUserId         NVARCHAR(100)       NOT NULL,
        CreatedAt               DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAt               DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_PlanningSessions_Clients
            FOREIGN KEY (ClientId) REFERENCES Clients(Id)
    );

    CREATE INDEX IX_PlanningSessions_ClientId
        ON PlanningSessions (ClientId);

    CREATE INDEX IX_PlanningSessions_CreatedByUserId
        ON PlanningSessions (CreatedByUserId);

    CREATE INDEX IX_PlanningSessions_Status
        ON PlanningSessions (Status);
END
GO
