using System.Text.Json;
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
            var formData = new ContactFormData();
            
            // Process all fields into the Fields dictionary
            foreach (var item in data)
            {
                if (item.Value is JsonElement jsonElement)
                {
                    switch (jsonElement.ValueKind)
                    {
                        case JsonValueKind.String:
                            formData.Fields[item.Key] = jsonElement.GetString() ?? string.Empty;
                            break;
                        case JsonValueKind.Number:
                            formData.Fields[item.Key] = jsonElement.GetRawText();
                            break;
                        case JsonValueKind.True:
                        case JsonValueKind.False:
                            formData.Fields[item.Key] = jsonElement.GetBoolean().ToString();
                            break;
                        case JsonValueKind.Object:
                            formData.Metadata[item.Key] = jsonElement.Deserialize<Dictionary<string, object>>()!;
                            break;
                        case JsonValueKind.Array:
                            formData.Fields[item.Key] = string.Join(", ", 
                                jsonElement.Deserialize<string[]>() ?? Array.Empty<string>());
                            break;
                    }
                }
                else if (item.Value != null)
                {
                    formData.Fields[item.Key] = item.Value.ToString() ?? string.Empty;
                }
            }

            // Only validate the core required fields
            var requiredFields = new[] { "name", "email", "phone" };
            var missingFields = requiredFields
                .Where(field => !formData.Fields.ContainsKey(field.ToLower()))
                .ToList();

            if (missingFields.Any())
            {
                throw new ArgumentException(
                    $"Missing required fields: {string.Join(", ", missingFields)}"
                );
            }

            return new ContactFormEmailTemplate(formData, _environment);
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            throw new ArgumentException("Failed to process form data", ex);
        }
    }
}