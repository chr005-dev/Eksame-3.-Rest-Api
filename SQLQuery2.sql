IF NOT EXISTS (SELECT 1 FROM dbo.ParkingSpaces WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT dbo.ParkingSpaces ON;

    INSERT INTO dbo.ParkingSpaces (Id)
    VALUES (1);

    SET IDENTITY_INSERT dbo.ParkingSpaces OFF;
END;

SELECT Id, IsOccupied, LastSeenAt
FROM dbo.ParkingSpaces
WHERE Id = 1;