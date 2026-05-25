namespace TattooStudio.API.Models;

public class Sketch
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsApproved { get; set; } = false;
    public string? ImageUrl { get; set; }

    public int MasterId { get; set; }
    public Master Master { get; set; } = null!;
    public int? StyleId { get; set; }     
    public Style? Style { get; set; }

    public ICollection<Session> Sessions { get; set; } = new List<Session>();
}
