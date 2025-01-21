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

        return _templateContent
            .Replace("{Name}", _data.Name)
            .Replace("{Email}", _data.Email)
            .Replace("{Phone}", _data.Phone)
            .Replace("{TopicsOfInterest}", _data.TopicsOfInterest ?? string.Empty);
    }
    
    public string GetTemplateName() => "contact-form";
}