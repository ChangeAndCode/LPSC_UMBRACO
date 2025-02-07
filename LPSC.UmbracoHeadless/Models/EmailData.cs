namespace LPSC.Models;
public record ContactFormData
{
    public Dictionary<string, string> Fields { get; init; } = new();
    public Dictionary<string, object> Metadata { get; init; } = new();
    
    // Only the core required fields have direct properties
    public string? Name => Fields.GetValueOrDefault("name");
    public string? Email => Fields.GetValueOrDefault("email");
    public string? Phone => Fields.GetValueOrDefault("phone");
}
