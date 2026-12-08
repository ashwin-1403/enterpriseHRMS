namespace Hrms.Domain.Enums;

public enum EmploymentStatus
{
    Active = 1,
    OnProbation = 2,
    OnNotice = 3,
    Inactive = 4
}

public enum EmploymentType
{
    FullTime = 1,
    PartTime = 2,
    Contract = 3,
    Intern = 4
}

public enum Gender
{
    Male = 1,
    Female = 2,
    Other = 3,
    PreferNotToSay = 4
}

public enum LeaveStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
