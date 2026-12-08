namespace Hrms.Application.Common.Security;

public static class Roles
{
    public const string Admin = "Admin";
    public const string HRManager = "HRManager";
    public const string Manager = "Manager";
    public const string Employee = "Employee";

    public static readonly string[] All = [Admin, HRManager, Manager, Employee];
}

public static class Policies
{
    /// <summary>Create / edit / deactivate employee records.</summary>
    public const string ManageEmployees = nameof(ManageEmployees);

    /// <summary>Access the leave approval inbox.</summary>
    public const string ApproveLeave = nameof(ApproveLeave);
}
