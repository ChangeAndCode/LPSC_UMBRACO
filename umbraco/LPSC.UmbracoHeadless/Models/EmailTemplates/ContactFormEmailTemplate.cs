namespace LPSC.Models.EmailTemplates;

public class ContactFormEmailTemplate : IEmailTemplate
{
    private readonly ContactFormData _data;
    
    public ContactFormEmailTemplate(ContactFormData data)
    {
        _data = data;
    }
    
    public string GenerateSubject() => "New Contact Form Submission";
    
    public string GenerateBody() => @$"
        <h2>New Contact Form Submission</h2>
        <p><strong>Name:</strong> {_data.Name}</p>
        <p><strong>Email:</strong> {_data.Email}</p>
        <p><strong>Phone:</strong> {_data.Phone}</p>
        <p><strong>Topics of Interest:</strong> {_data.TopicsOfInterest}</p>";
    
    public string GetTemplateName() => "contact-form";
}