namespace LPSC.Models.EmailTemplates;

public interface IEmailTemplate
{
    string GenerateSubject();
    string GenerateBody();
    string GetTemplateName();
}