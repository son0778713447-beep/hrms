namespace Hrms.Shared.Contracts;

public sealed record SkillCatalogItem(Guid Id, string Name);

public interface ISkillCatalogLookup
{
    Task<IReadOnlyList<SkillCatalogItem>> GetAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}

public interface IProjectManagerEligibilityLookup
{
    Task<bool> IsEligibleAsync(Guid employeeId, CancellationToken ct = default);
}
