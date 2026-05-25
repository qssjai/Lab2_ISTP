// Session.cs
using System.ComponentModel.DataAnnotations;

namespace TattooStudio.API.Models;

public class Session
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Статуси: Pending, Confirmed, Cancelled, Completed
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Pending";

    [Required]
    public DateTime ScheduledAt { get; set; }

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public int MasterId { get; set; }
    public Master Master { get; set; } = null!;

    public int? SketchId { get; set; }
    public Sketch? Sketch { get; set; }
}