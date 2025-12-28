-- Add AgeDate column to Tournaments table
-- This column stores the date at which participant ages are calculated for the tournament

-- Add the column (nullable initially to allow existing data)
ALTER TABLE Tournaments
ADD AgeDate DATETIME2 NULL;
GO

-- Update existing tournaments to use TournamentDate as AgeDate (default behavior)
UPDATE Tournaments
SET AgeDate = TournamentDate
WHERE AgeDate IS NULL;
GO

-- Make the column required (NOT NULL)
ALTER TABLE Tournaments
ALTER COLUMN AgeDate DATETIME2 NOT NULL;
GO

-- Verify the change
SELECT Id, Name, TournamentDate, AgeDate, IsActive
FROM Tournaments;
GO