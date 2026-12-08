using Hrms.Domain.Common;

namespace Hrms.Domain.Entities;

/// <summary>Company-wide public holiday; excluded from leave day calculations.</summary>
public class Holiday : AuditableEntity
{
    private Holiday() { } // EF Core

    public Holiday(DateOnly date, string name)
    {
        Date = date;
        Name = name.Trim();
    }

    public DateOnly Date { get; private set; }
    public string Name { get; private set; } = string.Empty;
}
