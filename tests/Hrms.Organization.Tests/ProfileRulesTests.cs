using Hrms.Modules.Organization.Endpoints;

namespace Hrms.Organization.Tests;

public sealed class ProfileRulesTests
{
    private static readonly Guid EmployeeId = Guid.Parse("22222222-2222-2222-2222-222222222203");

    [Fact]
    public void Admin_can_edit_any_employee()
        => Assert.True(ProfileRules.CanEditEmployee("Admin", Guid.NewGuid(), EmployeeId));

    [Fact]
    public void Employee_can_edit_only_self()
    {
        Assert.True(ProfileRules.CanEditEmployee("Employee", EmployeeId, EmployeeId));
        Assert.False(ProfileRules.CanEditEmployee("Employee", Guid.NewGuid(), EmployeeId));
        Assert.False(ProfileRules.CanEditEmployee("Employee", null, EmployeeId));
    }

    [Fact]
    public void Project_manager_cannot_edit_employee()
        => Assert.False(ProfileRules.CanEditEmployee("ProjectManager", EmployeeId, EmployeeId));

    [Theory]
    [InlineData(" nv003@hrms.local ", "nv003@hrms.local")]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    public void Optional_contact_values_are_trimmed_or_null(string? value, string? expected)
        => Assert.Equal(expected, ProfileRules.NormalizeOptional(value));

    [Theory]
    [InlineData("son@example.com", true)]
    [InlineData("not-an-email", false)]
    [InlineData("son@", false)]
    public void Email_validation(string value, bool expected)
        => Assert.Equal(expected, ProfileRules.IsValidEmail(value));

    [Theory]
    [InlineData("0900000001", true)]
    [InlineData("+84 900-000-001", true)]
    [InlineData("1234567", false)]
    [InlineData("12345678abc", false)]
    [InlineData("+12345678+", false)]
    public void Phone_validation(string value, bool expected)
        => Assert.Equal(expected, ProfileRules.IsValidPhone(value));

    [Fact]
    public void Only_admin_auto_approves_skill_changes()
    {
        Assert.True(ProfileRules.AutoApproveSkill("Admin"));
        Assert.False(ProfileRules.AutoApproveSkill("Employee"));
        Assert.False(ProfileRules.AutoApproveSkill("ProjectManager"));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(0, false)]
    [InlineData(6, false)]
    public void Skill_level_must_be_between_one_and_five(int level, bool expected)
        => Assert.Equal(expected, ProfileRules.IsValidSkillLevel(level));

    [Theory]
    [InlineData(0, true)]
    [InlineData(50, true)]
    [InlineData(-0.1, false)]
    [InlineData(50.1, false)]
    public void Years_must_be_between_zero_and_fifty(decimal years, bool expected)
        => Assert.Equal(expected, ProfileRules.IsValidYears(years));
}
