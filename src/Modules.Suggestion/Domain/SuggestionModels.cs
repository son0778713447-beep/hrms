using Hrms.Shared.Contracts;

namespace Hrms.Modules.Suggestion.Domain;

/// <summary>Mot ung vien da gom du du lieu tu cac lookup. Khong phu thuoc EF hay HTTP.</summary>
public sealed record SuggestionCandidate(
    Guid EmployeeId,
    string EmployeeCode,
    string FullName,
    string DepartmentName,
    string PositionName,
    DateOnly JoinedDate,
    decimal CurrentTotalPercent,
    IReadOnlyList<EmployeeSkillSnapshot> Skills,
    IReadOnlyList<DateOnly> LeaveDays);

/// <summary>Ket qua cham diem mot ung vien. S1..S4 trong khoang 0..1, Score trong khoang 0..100.</summary>
public sealed record SuggestionResult(
    Guid EmployeeId,
    string EmployeeCode,
    string FullName,
    string DepartmentName,
    string PositionName,
    decimal Score,
    decimal S1Skill,
    decimal S2Availability,
    decimal S3Experience,
    decimal S4RoleFit,
    decimal CurrentTotalPercent,
    int LeaveDays,
    IReadOnlyList<string> MatchedSkills,
    IReadOnlyList<string> MissingSkills,
    IReadOnlyList<string> Warnings);
