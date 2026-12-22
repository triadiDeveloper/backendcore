using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("")]
public sealed class HealthController(HealthCheckService checks) : ControllerBase
{
    [HttpGet("health")]
    public async Task<IActionResult> Health() => Status(await checks.CheckHealthAsync(_ => false, HttpContext.RequestAborted));

    [HttpGet("health/live")]
    public IActionResult Live() => Ok(new { status = "Healthy" });

    [HttpGet("ready")]
    [HttpGet("health/ready")]
    public async Task<IActionResult> Ready() => Status(await checks.CheckHealthAsync(c => c.Tags.Contains("ready"), HttpContext.RequestAborted));

    private IActionResult Status(HealthReport report) =>
        report.Status == HealthStatus.Healthy
            ? Ok(new { status = report.Status.ToString(), duration = report.TotalDuration })
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = report.Status.ToString(), duration = report.TotalDuration });
}
