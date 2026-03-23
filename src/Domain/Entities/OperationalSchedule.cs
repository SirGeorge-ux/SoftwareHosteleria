using System.ComponentModel.DataAnnotations;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Domain.Entities;

public class OperationalSchedule : BaseEntity, ITenantEntity
{
    public Guid DeviceLicenseId { get; set; }
    public DeviceLicense? License { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }
    
    [Required]
    public TimeSpan EndTime { get; set; }
}
