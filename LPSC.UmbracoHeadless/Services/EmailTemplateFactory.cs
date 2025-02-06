using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using LPSC.Models;
using LPSC.Models.EmailTemplates;

namespace LPSC.Services;

public interface IEmailTemplateFactory
{
    IEmailTemplate CreateTemplate(string templateName, Dictionary<string, object> data);
}

public class EmailTemplateFactory : IEmailTemplateFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHostEnvironment _environment;

    public EmailTemplateFactory(IServiceProvider serviceProvider, IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider;
        _environment = environment;
    }

    public IEmailTemplate CreateTemplate(string templateName, Dictionary<string, object> data)
    {
        return templateName.ToLower() switch
        {
            "contact-form" => CreateContactFormTemplate(data),
            _ => throw new ArgumentException($"Unknown template: {templateName}")
        };
    }

    private ContactFormEmailTemplate CreateContactFormTemplate(Dictionary<string, object> data)
    {
        try
        {
            // Convert dictionary to JSON then to strongly typed object
            var jsonElement = JsonSerializer.SerializeToElement(data);
            var formData = jsonElement.Deserialize<ContactFormData>(new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            });

            if (formData == null)
            {
                throw new ArgumentException("Failed to deserialize form data");
            }

            return new ContactFormEmailTemplate(formData, _environment);
        }
        catch (Exception ex) when (ex is JsonException || ex is ArgumentNullException)
        {
            var missingFields = new List<string>();
            
            if (!data.ContainsKey("name")) missingFields.Add("name");
            if (!data.ContainsKey("email")) missingFields.Add("email");
            if (!data.ContainsKey("phone")) missingFields.Add("phone");
            
            throw new ArgumentException(
                $"Invalid contact form data. Missing required fields: {string.Join(", ", missingFields)}", 
                ex
            );
        }
    }
}