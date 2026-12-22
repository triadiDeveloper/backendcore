using BackendCore.Application.Common;
using BackendCore.Application.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/companies")]
public sealed class CompanyController(CompanyService companies) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Page<CompanyRead>>> List([FromQuery] int offset = 0, [FromQuery] int limit = 50,
        [FromQuery] string? search = null, CancellationToken ct = default) =>
        Ok(await companies.ListAsync(new PageRequest(offset, limit, search), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CompanyRead>> Get(Guid id, CancellationToken ct) => Ok(await companies.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<CompanyRead>> Create(CompanyWrite request, CancellationToken ct) =>
        Ok(await companies.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CompanyRead>> Update(Guid id, CompanyWrite request, [FromHeader(Name = "If-Match")] string rowVersion,
        CancellationToken ct) => Ok(await companies.UpdateAsync(id, request, DecodeVersion(rowVersion), ct));

    [HttpPost("{id:guid}/lifecycle/{action}")]
    public async Task<ActionResult<CompanyRead>> Lifecycle(Guid id, string action, [FromHeader(Name = "If-Match")] string rowVersion,
        CancellationToken ct) => Ok(await companies.LifecycleAsync(id, action, DecodeVersion(rowVersion), ct));

    private static byte[] DecodeVersion(string value) => Convert.FromBase64String(value);
}
