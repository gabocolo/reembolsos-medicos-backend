-- V005_CreateAccountPlans.sql
-- Documento final del portafolio. Puede haber varias versiones por sesión.

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AccountPlans')
BEGIN
    CREATE TABLE AccountPlans (
        Id                  UNIQUEIDENTIFIER    NOT NULL PRIMARY KEY DEFAULT NEWID(),
        PlanningSessionId   UNIQUEIDENTIFIER    NOT NULL,
        Version             INT                 NOT NULL DEFAULT 1,
        Language            NVARCHAR(10)        NOT NULL DEFAULT 'es',
        Content             NVARCHAR(MAX)       NOT NULL,
        CreatedAt           DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_AccountPlans_PlanningSessions
            FOREIGN KEY (PlanningSessionId) REFERENCES PlanningSessions(Id)
    );

    CREATE INDEX IX_AccountPlans_PlanningSessionId
        ON AccountPlans (PlanningSessionId);
END
GO
