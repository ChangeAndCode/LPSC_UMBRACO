namespace LPSC.Models;
public class EmailRequest
{
    public string TemplateName { get; set; }
    public string To { get; set; }
    public Dictionary<string, object> TemplateData { get; set; }
}