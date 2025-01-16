namespace LPSC.Controllers;
using LPSC.Services;
using Microsoft.Extensions.Logging;
using LPSC.Models;
// EmailController.cs
using Microsoft.AspNetCore.Mvc;

[Route("api/[controller]")]
[ApiController]
public class EmailController : ControllerBase
{
    private readonly IEmailService _emailService;
    private readonly ILogger<EmailController> _logger;

    public EmailController(IEmailService emailService, ILogger<EmailController> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> SendEmail([FromBody] EmailRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _emailService.SendEmailAsync(request);
            
            if (result)
            {
                return Ok(new { message = "Email sent successfully" });
            }
            
            return StatusCode(500, new { message = "Failed to send email" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email");
            return StatusCode(500, new { message = "An unexpected error occurred" });
        }
    }
}