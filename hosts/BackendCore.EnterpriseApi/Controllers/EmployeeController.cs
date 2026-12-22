using BackendCore.Application.Common;
using BackendCore.Application.HumanResource;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/companies/{companyId:guid}/employees")]
public sealed class EmployeeController(EmployeeService employees) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Page<EmployeeRead>>> List(Guid companyId, [FromQuery] int offset = 0, [FromQuery] int limit = 50,
        [FromQuery] string? search = null, CancellationToken ct = default) =>
        Ok(await employees.ListAsync(companyId, new PageRequest(offset, limit, search), ct));

    [HttpPost]
    public async Task<ActionResult<EmployeeRead>> Create(Guid companyId, EmployeeWrite request, CancellationToken ct) =>
        Ok(await employees.CreateAsync(companyId, request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EmployeeRead>> Update(Guid companyId, Guid id, EmployeeWrite request,
        [FromHeader(Name = "If-Match")] string rowVersion, CancellationToken ct) =>
        Ok(await employees.UpdateAsync(companyId, id, request, DecodeVersion(rowVersion), ct));

    [HttpPost("{id:guid}/lifecycle/{action}")]
    public async Task<ActionResult<EmployeeRead>> Lifecycle(Guid companyId, Guid id, string action,
        [FromHeader(Name = "If-Match")] string rowVersion, CancellationToken ct) =>
        Ok(await employees.LifecycleAsync(companyId, id, action, DecodeVersion(rowVersion), ct));

    private static byte[] DecodeVersion(string value) => Convert.FromBase64String(value);
}
