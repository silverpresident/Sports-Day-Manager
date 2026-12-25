using System.ComponentModel.DataAnnotations;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;

namespace SportsDay.Lib.ViewModels;

/// <summary>Editable event-template fields for the administration UI.</summary>
public sealed class EventTemplateFormViewModel
{
    public Guid Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    public DivisionType GenderGroup { get; set; }
    [Range(0, 4)] public int ClassGroupNumber { get; set; }
    [Required, StringLength(50)] public string Category { get; set; } = string.Empty;
    public EventType Type { get; set; }
    [Required, StringLength(20)] public string PointSystem { get; set; } = "9,7,6,5,4,3,2,1";
    public int ParticipantMaxAge { get; set; }
    public int ParticipantLimit { get; set; }
    public int MaxParticipantsPerHouse { get; set; }
    public decimal? Record { get; set; }
    public string? RecordHolder { get; set; }
    public int? RecordSettingYear { get; set; }
    public string? RecordNote { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public string ClassGroupLabel => ClassGroupNumber == 0 ? "Open" : $"Class {ClassGroupNumber}";
    public string Label => $"{GenderGroup} {ClassGroupLabel} {Name}";

    public static EventTemplateFormViewModel FromEntity(EventTemplate template) => new()
    {
        Id = template.Id, Name = template.Name, GenderGroup = template.GenderGroup,
        ClassGroupNumber = template.ClassGroupNumber, Category = template.Category, Type = template.Type,
        PointSystem = template.PointSystem, ParticipantMaxAge = template.ParticipantMaxAge,
        ParticipantLimit = template.ParticipantLimit, MaxParticipantsPerHouse = template.MaxParticipantsPerHouse,
        Record = template.Record, RecordHolder = template.RecordHolder, RecordSettingYear = template.RecordSettingYear,
        RecordNote = template.RecordNote, IsActive = template.IsActive, Description = template.Description,
        CreatedAt = template.CreatedAt, CreatedBy = template.CreatedBy, UpdatedAt = template.UpdatedAt,
        UpdatedBy = template.UpdatedBy
    };

    public EventTemplate ToEntity(string? createdBy = null, string? updatedBy = null) => new()
    {
        Id = Id, Name = Name, GenderGroup = GenderGroup, ClassGroupNumber = ClassGroupNumber,
        Category = Category, Type = Type, PointSystem = PointSystem, ParticipantMaxAge = ParticipantMaxAge,
        ParticipantLimit = ParticipantLimit, MaxParticipantsPerHouse = MaxParticipantsPerHouse, Record = Record,
        RecordHolder = RecordHolder, RecordSettingYear = RecordSettingYear, RecordNote = RecordNote,
        IsActive = IsActive, Description = Description, CreatedAt = CreatedAt, CreatedBy = createdBy ?? CreatedBy ?? string.Empty,
        UpdatedBy = updatedBy ?? UpdatedBy
    };
}
