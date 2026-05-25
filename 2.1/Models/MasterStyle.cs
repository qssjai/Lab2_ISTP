namespace TattooStudio.API.Models;

public class MasterStyle
{
    public int MasterId { get; set; }
    public Master Master { get; set; } = null!;

    public int StyleId { get; set; }
    public Style Style { get; set; } = null!;
}

