using System.ComponentModel.DataAnnotations;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Domain.Entities;

public class DeviceLicense : BaseEntity, ITenantEntity
{
    public LicenseType Type { get; set; } = LicenseType.FULL;
    
    [Range(0, 24)]
    public int ContractedHours { get; set; } = 8;
    
    public bool IsActive { get; set; } = true;

    // Horarios operativos configurados localmente por el cliente
    public ICollection<OperationalSchedule> Schedules { get; set; } = new List<OperationalSchedule>();
}
