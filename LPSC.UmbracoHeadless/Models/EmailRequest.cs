// EmailRequest.cs
using System.ComponentModel.DataAnnotations;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Annotations;

namespace LPSC.Models;

/// <summary>
/// Request model for sending emails using templates
/// </summary>
/// <example>
/// {
///   "templateName": "contact-form",
///   "to": "contact@startup.example.com",
///   "templateData": {
///     "name": "John Doe",
///     "email": "john.doe@example.com",
///     "phone": "1234567890",
///     "areasOfSpecialization": "Machine Learning",
///     "topicsToFollowUp": ["AI Ethics", "Neural Networks"],
///     "supportType": "Mentorship"
///   }
/// }
/// </example>
[SwaggerSchema(
    Title = "Email Request",
    Description = "Request model for sending emails using templates"
)]
public class EmailRequest
{
    [Required]
    [SwaggerSchema(
        Description = "Name of the email template to use. For contact forms, use 'contact-form'"
    )]
    public string TemplateName { get; set; } = string.Empty;

    [Required]
    [SwaggerSchema(
        Description = "Email address to send to"
    )]
    public string To { get; set; } = string.Empty;

    [Required]
    [SwaggerSchema(
        Description = "Data to populate the template. For contact forms, 'name', 'email', and 'phone' are required"
    )]
    public Dictionary<string, object> TemplateData { get; set; } = new();
}