namespace Hrms.Modules.Allocation.Domain;

public static class ScopeRules
{
    /// <summary>Id trong yeu cau nam ngoai pham vi cho phep. Rong nghia la hop le.</summary>
    public static IReadOnlyList<Guid> OutsideScope(
        IReadOnlyCollection<Guid> requested, IReadOnlyCollection<Guid> allowed)
    {
        var ok = allowed.Distinct().ToHashSet();
        return requested.Distinct().Where(id => !ok.Contains(id)).ToList();
    }
}