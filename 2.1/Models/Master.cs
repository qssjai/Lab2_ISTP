// Master.cs
using System.ComponentModel.DataAnnotations;

namespace TattooStudio.API.Models;

public class Master
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Range(0, 50)]
    public int Experience { get; set; }

    public string? PhotoUrl { get; set; }

    public ICollection<MasterStyle> MasterStyles { get; set; } = new List<MasterStyle>();
    public ICollection<Sketch> Sketches { get; set; } = new List<Sketch>();
    public ICollection<Session> Sessions { get; set; } = new List<Session>();
}