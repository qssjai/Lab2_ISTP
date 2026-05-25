namespace TattooStudio.API.Models;

public class Style
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<MasterStyle> MasterStyles { get; set; } = new List<MasterStyle>();
}
