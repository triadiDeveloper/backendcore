using BackendCore.Application.Common;
using BackendCore.Application.HumanResource;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[Authorize]
[Route("odata/employees")]
public sealed class EmployeeODataController(EmployeeService employees) : GenericODataController<EmployeeRead>
{
    [HttpGet]
    public async Task<ActionResult<Page<EmployeeRead>>> Get([FromQuery] Guid companyId, CancellationToken ct)
    {
        if (companyId == Guid.Empty) throw new BadHttpRequestException("Query parameter 'companyId' is required.");
        var query = ReadBoundedQuery(Request, new HashSet<string>(StringComparer.Ordinal) { "Code", "Name" });
        return Ok(PageResponse(await employees.ListAsync(companyId, new PageRequest(query.Offset, query.Limit, query.Search), ct), query.Select, query.Count));
    }
}
