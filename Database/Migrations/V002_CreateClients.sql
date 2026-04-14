-- V002_CreateClients.sql
-- Clientes (empresas) que el comercial quiere analizar.

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Clients')
BEGIN
    CREATE TABLE Clients (
        Id              UNIQUEIDENTIFIER    NOT NULL PRIMARY KEY DEFAULT NEWID(),
        Name            NVARCHAR(200)       NOT NULL,
        Industry        NVARCHAR(100)       NOT NULL,
        Country         NVARCHAR(100)       NOT NULL,
        Website         NVARCHAR(500)       NULL,
        Description     NVARCHAR(MAX)       NULL,
        LinkedInUrl     NVARCHAR(500)       NULL,
        CreatedByUserId NVARCHAR(100)       NOT NULL,
        CreatedAt       DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAt       DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME()
    );

    CREATE INDEX IX_Clients_CreatedByUserId
        ON Clients (CreatedByUserId);
END
GO
