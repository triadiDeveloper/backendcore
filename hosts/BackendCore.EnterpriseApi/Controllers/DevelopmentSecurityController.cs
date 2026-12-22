using BackendCore.EnterpriseApi.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = false)]
[Route("api/v1/development/security")]
public sealed class DevelopmentSecurityController(IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("json-masking")]
    public IActionResult JsonMasking()
    {
        if (!environment.IsDevelopment()) return NotFound();
        var payload = new
        {
            username = "synthetic-user",
            password = "synthetic-password",
            accessToken = "synthetic-access-token",
            profile = new { email = "synthetic@example.test", recoveryCode = "synthetic-recovery-code" }
        };
        return Ok(JsonMasker.Mask(payload));
    }
}
