using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Data.Models.Entities;

public class Zone
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public int Floor { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal AreaSqM { get; set; }

    public ZoneType ZoneType { get; set; }

    /// <summary>
    /// Place of the room on the floor plan, in plan units (one unit is 10 px; a floor is 66 × 30 units).
    /// Zones without a place are not drawn on the plan.
    /// </summary>
    public int? PlanX { get; set; }

    public int? PlanY { get; set; }

    public int? PlanWidth { get; set; }

    public int? PlanHeight { get; set; }

    public Guid BuildingId { get; set; }

    public Building Building { get; set; } = null!;

    public ICollection<MeterPoint> MeterPoints { get; set; } = new List<MeterPoint>();
}
