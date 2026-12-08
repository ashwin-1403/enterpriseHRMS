using Hrms.Domain.Common;

namespace Hrms.Domain.Entities;

public class Department : AuditableEntity
{
    private Department() { } // EF Core

    public Department(string code, string name, string? description = null)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description;
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public ICollection<Employee> Employees { get; private set; } = new List<Employee>();
}
