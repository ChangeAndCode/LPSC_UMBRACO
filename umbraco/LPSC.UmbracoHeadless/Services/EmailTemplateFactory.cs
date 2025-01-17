// Services/IEmailTemplateFactory.cs
using LPSC.Models;
using LPSC.Models.EmailTemplates;

namespace LPSC.Services;

public interface IEmailTemplateFactory
{
    IEmailTemplate CreateTemplate(string templateName, Dictionary<string, object> data);
}


public class EmailTemplateFactory : IEmailTemplateFactory
{
    public IEmailTemplate CreateTemplate(string templateName, Dictionary<string, object> data)
    {
        return templateName.ToLower() switch
        {
            "contact-form" => new ContactFormEmailTemplate(
                new ContactFormData(
                    data["name"].ToString(),
                    data["email"].ToString(),
                    data["phone"].ToString(),
                    data["topicsOfInterest"].ToString()
                )),
            
            _ => throw new ArgumentException($"Unknown template: {templateName}")
        };
    }
}