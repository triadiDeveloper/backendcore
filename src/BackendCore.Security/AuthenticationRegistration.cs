using System.Security.Claims;
using BackendCore.Application.Common;
using BackendCore.Application.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace BackendCore.Security;

public sealed class HttpActor(IHttpContextAccessor context) : IActor
{
    public const string TenantClaim = "backendcore:verified-tenant";
    public const string UserClaim = "backendcore:verified-user";
    public Guid TenantId => Read(TenantClaim);
    public Guid UserId => Read(UserClaim);
    private Guid Read(string name) => context.HttpContext?.User is { Identity.IsAuthenticated: true } user &&
        Guid.TryParse(user.FindFirstValue(name), out var id) && id != Guid.Empty ? id : throw new AccessDeniedException();
}

public static class AuthenticationRegistration
{
    public const string DeviceCookie = "__Host-BackendCoreDevice";
    public static IServiceCollection AddBackendCoreAuthentication(this IServiceCollection services, string? authority, string? audience)
    {
        if (authority is not null && (!Uri.TryCreate(authority, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo)))
            throw new ArgumentException("Authentication authority must use HTTPS without embedded credentials.");
        services.AddHttpContextAccessor();
        services.AddScoped<IActor, HttpActor>();
        services.AddScoped<ICurrentSession, HttpCurrentSession>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.Authority = authority;
            options.Audience = audience;
            options.RequireHttpsMetadata = true;
            options.IncludeErrorDetails = false;
            options.SaveToken = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async ctx =>
                {
                    var principal = ctx.Principal!;
                    // Never trust actor claims supplied by a token issuer; resolve through the authoritative session.
                    var identities = principal.Identities.ToArray();
                    foreach (var identity in identities)
                        foreach (var claim in identity.Claims.Where(c => c.Type is HttpActor.TenantClaim or HttpActor.UserClaim).ToArray())
                            identity.RemoveClaim(claim);
                    var subject = principal.FindAll("sub").ToArray();
                    var sid = principal.FindAll("sid").ToArray();
                    if (subject.Length != 1 || sid.Length != 1) { ctx.Fail("Invalid session."); return; }
                    var validator = ctx.HttpContext.RequestServices.GetRequiredService<ISessionValidator>();
                    var verified = await validator.ValidateAsync(ctx.SecurityToken.Issuer, subject[0].Value, sid[0].Value, ctx.HttpContext.RequestAborted);
                    if (verified is null) { ctx.Fail("Invalid session."); return; }
                    if (verified.DeviceId is not null)
                    {
                        var devices = ctx.HttpContext.RequestServices.GetService<IPasskeyOperations>();
                        if (devices is null || !ctx.Request.Cookies.TryGetValue(DeviceCookie, out var credential) ||
                            !await devices.ValidateDeviceAsync(verified, credential, ctx.HttpContext.RequestAborted))
                        { ctx.Fail("Invalid session."); return; }
                    }
                    ctx.HttpContext.Items[typeof(VerifiedSession)] = verified;
                    ((ClaimsIdentity)principal.Identity!).AddClaims([
                        new Claim(HttpActor.TenantClaim, verified.TenantId.ToString()), new Claim(HttpActor.UserClaim, verified.UserId.ToString())]);
                }
            };
        });
        services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser().Build());
        return services;
    }
}

public sealed class HttpCurrentSession(IHttpContextAccessor context) : ICurrentSession
{
    public VerifiedSession Current => context.HttpContext?.Items[typeof(VerifiedSession)] is VerifiedSession session
        ? session : throw new AccessDeniedException();
}
