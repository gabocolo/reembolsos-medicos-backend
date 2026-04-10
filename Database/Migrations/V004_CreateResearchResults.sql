-- V004_CreateResearchResults.sql
-- Hallazgos individuales de investigación con source attribution obligatoria.

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ResearchResults')
BEGIN
    CREATE TABLE ResearchResults (
        Id                  UNIQUEIDENTIFIER    NOT NULL PRIMARY KEY DEFAULT NEWID(),
        PlanningSessionId   UNIQUEIDENTIFIER    NOT NULL,
        Source              INT                 NOT NULL,   -- 0=Web, 1=LinkedIn, 2=Press, 3=Rag, 4=Manual
        SourceName          NVARCHAR(200)       NOT NULL,
        SourceUrl           NVARCHAR(1000)      NOT NULL,
        SourceDate          DATETIME2           NULL,
        Title               NVARCHAR(500)       NOT NULL,
        Snippet             NVARCHAR(MAX)       NOT NULL,
        Relevance           FLOAT               NOT NULL DEFAULT 0,  -- 0.0 a 1.0
        Category            NVARCHAR(100)       NOT NULL,
        CreatedAt           DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_ResearchResults_PlanningSessions
            FOREIGN KEY (PlanningSessionId) REFERENCES PlanningSessions(Id)
    );

    CREATE INDEX IX_ResearchResults_PlanningSessionId
        ON ResearchResults (PlanningSessionId);
END
GO
