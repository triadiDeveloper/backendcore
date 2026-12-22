using BackendCore.EnterpriseApi.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = false)]
[Route("api/v1/development/security")]
public sealed class DevelopmentSecurityController(
    IWebHostEnvironment environment,
    IDataProtectionProvider protectionProvider) : ControllerBase
{
    private const string PayloadPurpose = "BackendCore.Development.Payload.v1";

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

    [HttpPost("payload/encrypt")]
    public IActionResult EncryptPayload([FromBody] DevelopmentPayloadRequest request)
    {
        if (!environment.IsDevelopment()) return NotFound();

        var plaintext = JsonSerializer.Serialize(new
        {
            request.Message,
            request.SensitiveValue,
            issuedAtUtc = DateTimeOffset.UtcNow
        });
        var protectedPayload = protectionProvider
            .CreateProtector(PayloadPurpose)
            .Protect(plaintext);

        return Ok(new
        {
            protectedPayload,
            contentType = "application/json",
            protection = "ASP.NET Core Data Protection",
            purpose = PayloadPurpose
        });
    }

    [HttpPost("payload/decrypt")]
    public IActionResult DecryptPayload([FromBody] ProtectedPayloadRequest request)
    {
        if (!environment.IsDevelopment()) return NotFound();

        try
        {
            var plaintext = protectionProvider
                .CreateProtector(PayloadPurpose)
                .Unprotect(request.ProtectedPayload);
            return Content(plaintext, "application/json");
        }
        catch (Exception ex) when (ex is FormatException || ex is System.Security.Cryptography.CryptographicException)
        {
            return BadRequest(new { error = "The protected payload is invalid or cannot be decrypted." });
        }
    }

    public sealed record DevelopmentPayloadRequest(string Message, string SensitiveValue);
    public sealed record ProtectedPayloadRequest(string ProtectedPayload);
}
