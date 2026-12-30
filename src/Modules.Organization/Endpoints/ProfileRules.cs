using System.Net.Mail;

namespace Hrms.Modules.Organization.Endpoints;

/// <summary>Pure validation and scope rules shared by profile endpoints and tests.</summary>
public static class ProfileRules
{
    public static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static bool CanEditEmployee(string role, Guid? actorEmployeeId, Guid targetEmployeeId)
        => role == "Admin" || (role == "Employee" && actorEmployeeId == targetEmployeeId);

    public static bool IsValidEmail(string value)
    {
        try
        {
            var address = new MailAddress(value);
            return string.Equals(address.Address, value, StringComparison.OrdinalIgnoreCase)
                && value.Contains('@', StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool IsValidPhone(string value)
    {
        if (value.Length is < 8 or > 30)
            return false;

        var digits = value.Count(char.IsDigit);
        if (digits is < 8 or > 15)
            return false;

        var start = value.StartsWith('+') ? 1 : 0;
        return value.Skip(start).All(c => char.IsDigit(c) || c is ' ' or '-' or '(' or ')');
    }

    public static bool AutoApproveSkill(string role) => role == "Admin";

    public static bool IsValidSkillLevel(int level) => level is >= 1 and <= 5;

    public static bool IsValidYears(decimal years) => years is >= 0 and <= 50;
}
