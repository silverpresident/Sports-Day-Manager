# Age Calculation in Sports Day Manager

## Overview

Participant ages are intended to be calculated from the **Tournament's AgeDate** field, not the current date. This provides a consistent tournament cutoff date.

## Tournament AgeDate Field

### Purpose
The `AgeDate` field on the Tournament model specifies the date that should be used to calculate all participant ages for that tournament. This is typically:
- The tournament date itself
- The start of the school year
- A specific cutoff date defined by the school's athletic policies

### Database Schema
```sql
ALTER TABLE Tournaments
ADD AgeDate DATETIME2 NOT NULL;
```

### Model Definition
```csharp
[Required]
public DateTime AgeDate { get; set; }
```

## Age Calculation Logic

### Formula
```csharp
var age = ageDate.Year - dateOfBirth.Year;
if (dateOfBirth.Date > ageDate.AddYears(-age)) age--;
```

This formula:
1. Calculates the difference in years between the age date and date of birth
2. Adjusts down by 1 if the participant hasn't reached their birthday yet as of the age date

### Example
- Participant born: January 15, 2010
- Tournament AgeDate: September 1, 2024
- Calculated age: 14 years (birthday has passed as of Sept 1)

- Participant born: November 20, 2010
- Tournament AgeDate: September 1, 2024
- Calculated age: 13 years (birthday hasn't occurred yet as of Sept 1)

## Implementation Locations

### Service Layer
**File**: [`SportsDay.Lib/Services/ParticipantService.cs`](../SportsDay.Lib/Services/ParticipantService.cs)

Both `CreateAsync()` and `UpdateAsync()` methods:
1. Retrieve the tournament using the participant's `TournamentId`
2. Use the tournament's `AgeDate` for age calculation
3. Store the calculated age in `participant.AgeInYears`
4. Resolve the configured `EventClassGroup` for that age and store its number and name in `ClassGroupNumber` and `AgeGroup`

```csharp
// Get tournament to use its AgeDate for age calculation
var tournament = await _context.Tournaments.FindAsync(participant.TournamentId);
var ageDate = tournament.AgeDate;
var age = ageDate.Year - participant.DateOfBirth.Year;
if (participant.DateOfBirth.Date > ageDate.AddYears(-age)) age--;
participant.AgeInYears = age;
```

All MVC and MCP participant write paths use `ParticipantService`; callers cannot choose an age or class group. The Admin UI displays the current classification but does not submit it for editing.

## User Interface

### Tournament Management
The views display an AgeDate field when creating or editing a tournament, but the current controller binding defect means the submitted value is not persisted. After the defect is fixed, administrators should set it as follows:

**Create Tournament**: [`/Admin/Tournaments/Create`](../SportsDay.Web/Areas/Admin/Views/Tournaments/Create.cshtml)
- Field: "Age Calculation Date"
- Help text: "Date used to calculate participant ages (typically the tournament date or start of school year)"

**Edit Tournament**: [`/Admin/Tournaments/Edit`](../SportsDay.Web/Areas/Admin/Views/Tournaments/Edit.cshtml)
- Same field and help text as Create

**Tournament Details**: [`/Admin/Tournaments/Details`](../SportsDay.Web/Areas/Admin/Views/Tournaments/Details.cshtml)
- Displays the AgeDate with label "Age Date"
- Shows formatted date and note: "Date used for age calculations"

## Database Migration

To add the AgeDate field to existing databases, run the SQL script:

**File**: [`SQL/add-agedate-to-tournament.sql`](../SQL/add-agedate-to-tournament.sql)

The script:
1. Adds the `AgeDate` column as nullable
2. Updates existing tournaments to use `TournamentDate` as the default `AgeDate`
3. Makes the column required (NOT NULL)

```sql
-- Run this script to add AgeDate to existing databases
sqlcmd -S (localdb)\mssqllocaldb -d SportsDay -i SQL/add-agedate-to-tournament.sql
```

## Best Practices

### Setting the AgeDate
1. **School Year Start**: Use September 1st or the official school year start date if age groups are based on school year
2. **Tournament Date**: Use the actual tournament date if ages should be calculated as of the event day
3. **Consistent Policy**: Use the same date calculation method across all tournaments for consistency

### Participant Registration
- Participant service and house-leader flows calculate age when participants are created or updated
- The calculated age is stored in the `AgeInYears` field
- Age is recalculated on every update to ensure accuracy if date of birth is changed

### Class Group Assignment
Participants are assigned to class groups (Open, Class 1-4) based on their calculated age:
- Class 4: Ages 12 and under
- Class 3: Ages 14 and under
- Class 2: Ages 16 and under
- Class 1: Ages 19 and under
- Open: No age limit

## Future Enhancements

Potential improvements to the age calculation system:
1. Bulk age/classification recalculation if a tournament AgeDate or class-group thresholds are changed
2. Age distribution reports for tournament planning
