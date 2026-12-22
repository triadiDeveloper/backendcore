using BackendCore.Application.Common;
using BackendCore.Application.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendCore.EnterpriseApi.Controllers;

[ApiController]
[Authorize]
[Route("odata/companies")]
public sealed class CompanyODataController(CompanyService companies) : GenericODataController<CompanyRead>
{
    [HttpGet]
    public async Task<ActionResult<Page<CompanyRead>>> Get(
        [FromQuery(Name = "$select")] string? select = null,
        [FromQuery(Name = "$filter")] string? filter = null,
        [FromQuery(Name = "$top")] int? top = null,
        [FromQuery(Name = "$skip")] int? skip = null,
        [FromQuery(Name = "$count")] bool? count = null,
        CancellationToken ct = default)
    {
        var query = ReadBoundedQuery(Request, new HashSet<string>(StringComparer.Ordinal) { "Code", "Name" });
        return Ok(PageResponse(await companies.ListAsync(new PageRequest(query.Offset, query.Limit, query.Search), ct), query.Select, query.Count));
    }
}
