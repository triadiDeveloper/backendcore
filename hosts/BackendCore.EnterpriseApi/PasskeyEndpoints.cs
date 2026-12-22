using System.Text.Json;
using BackendCore.Application.Security;
using BackendCore.Security;

namespace BackendCore.EnterpriseApi;

public sealed record PasskeyCompletion(Guid ChallengeId, string CredentialJson);
public sealed record DeviceConsent(bool Consent);

public static class PasskeyEndpoints
{
    public static void MapNativePasskeys(this WebApplication app)
    {
        var routes = app.MapGroup("/api/v1/security");
        routes.RequireAuthorization();
        routes.WithRequestTimeout("bounded");
        routes.MapPost("/passkeys/enrollment/options", async (PasskeyService service, CancellationToken ct) =>
            Options(await service.BeginEnrollmentAsync(ct)));
        routes.MapPost("/passkeys/enrollment/complete", async (PasskeyCompletion request, PasskeyService service, CancellationToken ct) =>
        {
            await service.CompleteEnrollmentAsync(request.ChallengeId, request.CredentialJson, ct);
            return Results.NoContent();
        });
        routes.MapGet("/devices", async (PasskeyService service, CancellationToken ct) => Results.Ok(await service.ListDevicesAsync(ct)));
        routes.MapPost("/devices/registration/options", async (DeviceConsent request, PasskeyService service, CancellationToken ct) =>
            Options(await service.BeginDeviceRegistrationAsync(request.Consent, ct)));
        routes.MapPost("/devices/registration/complete", async (PasskeyCompletion request, PasskeyService service, HttpContext context, CancellationToken ct) =>
        {
            var result = await service.CompleteDeviceRegistrationAsync(request.ChallengeId, request.CredentialJson, ct);
            context.Response.Cookies.Append(AuthenticationRegistration.DeviceCookie, result.Credential, new CookieOptions
            {
                Secure = true,
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Path = "/",
                IsEssential = false,
                Expires = result.Device.ExpiresAt
            });
            return Results.Ok(result.Device);
        });
        routes.MapPost("/devices/{id:guid}/revocation/options", async (Guid id, PasskeyService service, CancellationToken ct) =>
            Options(await service.BeginDeviceRevocationAsync(id, ct)));
        routes.MapPost("/devices/revocation/complete", async (PasskeyCompletion request, PasskeyService service, CancellationToken ct) =>
        {
            await service.CompleteDeviceRevocationAsync(request.ChallengeId, request.CredentialJson, ct);
            return Results.NoContent();
        });
    }

    private static IResult Options(PasskeyOptions result) => Results.Ok(new
    { result.ChallengeId, Options = JsonSerializer.Deserialize<JsonElement>(result.OptionsJson), result.ExpiresAt });
}
