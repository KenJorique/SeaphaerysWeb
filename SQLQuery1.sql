CREATE TABLE Ports (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Name      NVARCHAR(MAX) NOT NULL,
    DateAdded DATETIME2 NOT NULL DEFAULT GETDATE()
);

INSERT INTO Ports (Name, DateAdded) VALUES ('Manila',  GETDATE());
INSERT INTO Ports (Name, DateAdded) VALUES ('Cebu',    GETDATE());
INSERT INTO Ports (Name, DateAdded) VALUES ('Davao',   GETDATE());
INSERT INTO Ports (Name, DateAdded) VALUES ('Iloilo',  GETDATE());
INSERT INTO Ports (Name, DateAdded) VALUES ('Bacolod', GETDATE());
INSERT INTO Ports (Name, DateAdded) VALUES ('Palawan', GETDATE());
