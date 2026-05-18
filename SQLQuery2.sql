CREATE TABLE Accommodations (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    ShipName  NVARCHAR(MAX) NOT NULL,
    Type      NVARCHAR(MAX) NOT NULL,
    Price     DECIMAL(18,2) NOT NULL DEFAULT 0
);

WITH UniqueShips AS (
    SELECT DISTINCT Name FROM Ships WHERE Name IS NOT NULL
),
Types AS (
    SELECT 'Cabin'    AS AccType UNION ALL
    SELECT 'Sea View'            UNION ALL
    SELECT 'Suite'
)
INSERT INTO Accommodations (ShipName, Type, Price)
SELECT s.Name, t.AccType, 0
FROM UniqueShips s
CROSS JOIN Types t;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
VALUES ('20260327000000_AddAccommodationsTable', '8.0.0');
