using System.ComponentModel.DataAnnotations;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;

namespace SportsDay.Lib.ViewModels;

/// <summary>Editable event fields for the administration UI.</summary>
public sealed class EventFormViewModel
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    [Required] public int EventNumber { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [Required] public DivisionType GenderGroup { get; set; }
    public DivisionType DivisionId { get => GenderGroup; set => GenderGroup = value; }
    [Range(0, 4)] public int ClassGroupNumber { get; set; }
    [Required, StringLength(50)] public string Category { get; set; } = string.Empty;
    [Required] public EventType Type { get; set; }
    [Required, StringLength(20)] public string PointSystem { get; set; } = "9,7,6,5,4,3,2,1";
    [Range(0, int.MaxValue)] public int ParticipantMaxAge { get; set; }
    [Range(0, int.MaxValue)] public int ParticipantLimit { get; set; }
    [Range(0, int.MaxValue)] public int MaxParticipantsPerHouse { get; set; }
    public DateTime? ScheduledTime { get; set; }
    public decimal? Record { get; set; }
    [StringLength(100)] public string? RecordHolder { get; set; }
    public EventStatus Status { get; set; }
    public bool IsPublished { get; set; }
    public int ParticipantCount { get; set; }
    public int RecordedResultCount { get; set; }
    public int NewRecordCount { get; set; }
    public ICollection<Result> Results { get; set; } = new List<Result>();
    public DivisionType Division => GenderGroup;
    public string ClassGroupLabel => ClassGroupNumber == 0 ? "Open" : $"Class {ClassGroupNumber}";
    public string Label => $"{GenderGroup} {ClassGroupLabel} {Name}";

    public static EventFormViewModel FromEntity(Event evt) => new()
    {
        Id = evt.Id, TournamentId = evt.TournamentId, EventNumber = evt.EventNumber, Name = evt.Name,
        GenderGroup = evt.GenderGroup, ClassGroupNumber = evt.ClassGroupNumber, Category = evt.Category,
        Type = evt.Type, PointSystem = evt.PointSystem, ParticipantMaxAge = evt.ParticipantMaxAge,
        ParticipantLimit = evt.ParticipantLimit, MaxParticipantsPerHouse = evt.MaxParticipantsPerHouse,
        ScheduledTime = evt.ScheduledTime, Record = evt.Record, RecordHolder = evt.RecordHolder,
        Status = evt.Status, IsPublished = evt.IsPublished, ParticipantCount = evt.Results.Count,
        RecordedResultCount = evt.Results.Count(r => r.Placement.HasValue || r.SpeedOrDistance.HasValue),
        NewRecordCount = evt.Results.Count(r => r.IsNewRecord), Results = evt.Results
    };

    public Event ToEntity(string? createdBy = null, string? updatedBy = null) => new()
    {
        Id = Id, TournamentId = TournamentId, EventNumber = EventNumber, Name = Name,
        GenderGroup = GenderGroup, ClassGroupNumber = ClassGroupNumber, AgeGroup = string.Empty,
        Category = Category, Type = Type, PointSystem = PointSystem, ParticipantMaxAge = ParticipantMaxAge,
        ParticipantLimit = ParticipantLimit, MaxParticipantsPerHouse = MaxParticipantsPerHouse,
        ScheduledTime = ScheduledTime, Record = Record, RecordHolder = RecordHolder,
        Status = Status, IsPublished = IsPublished, CreatedBy = createdBy ?? string.Empty, UpdatedBy = updatedBy
    };
}
