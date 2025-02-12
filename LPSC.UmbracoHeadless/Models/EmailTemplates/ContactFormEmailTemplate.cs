using System.Text;
namespace LPSC.Models.EmailTemplates;

public class ContactFormEmailTemplate : IEmailTemplate
{
    private readonly ContactFormData _data;
    private readonly IHostEnvironment _environment;
    private string _templateContent;
    
    public ContactFormEmailTemplate(ContactFormData data, IHostEnvironment environment)
    {
        _data = data;
        _environment = environment;
    }
    
    public string GenerateSubject() => "New Contact Form Submission";
    
    public string GenerateBody()
    {
        if (string.IsNullOrEmpty(_templateContent))
        {
            var templatePath = Path.Combine(
                _environment.ContentRootPath,
                "EmailTemplates",
                "Templates",
                "contact-form-template.html"
            );

            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException(
                    $"Email template not found at {templatePath}. " +
                    "Make sure the template file exists and is being copied to the output directory."
                );
            }

            _templateContent = File.ReadAllText(templatePath);
        }

        var template = _templateContent;
        
        // Build contact info section first
        var fieldsBuilder = new StringBuilder();
        
        // Always add core fields first if they exist
        var coreFields = new[] { "name", "email", "phone" };
        foreach (var field in coreFields)
        {
            if (_data.Fields.TryGetValue(field, out var value))
            {
                fieldsBuilder.AppendLine($@"
                    <div style=""margin-bottom: 10px;"">
                        <strong style=""color: #1a73e8; text-transform: uppercase;"">{field}:</strong>
                        <span style=""color: #202124;"">{value}</span>
                    </div>");
            }
        }
        
        // Then add all other fields
        foreach (var field in _data.Fields.Where(f => !coreFields.Contains(f.Key.ToLower())))
        {
            fieldsBuilder.AppendLine($@"
                <div style=""margin-bottom: 10px;"">
                    <strong style=""color: #1a73e8; text-transform: uppercase;"">{field.Key}:</strong>
                    <span style=""color: #202124;"">{field.Value}</span>
                </div>");
        }

        // Replace the placeholders
        template = template.Replace("{{formTitle}}", "New Form Submission");
        template = template.Replace("{{dynamicFields}}", fieldsBuilder.ToString());

        return template;
    }
    
    public string GetTemplateName() => "contact-form";
}