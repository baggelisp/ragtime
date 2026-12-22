using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ragtime.Api.Http;

/// <summary>
/// Limits per client address, because a visitor can drop the session cookie at will: hourly and daily ones, and
/// daily limits over all addresses, because those are cheap too.
/// </summary>
public static class RateLimitExtensions
{
    private const string LimitedCode = "rate_limited";
    private const string UnknownClient = "unknown";
    private const int SegmentsPerWindow = 6;
    private const int IPv6NetworkBytes = 8;
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    public static IHostApplicationBuilder AddRagtimeRateLimits(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<RateLimitOptions>>((forwarded, limits) =>
            {
                if (limits.Value.TrustedProxies == 0) return;

                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                forwarded.ForwardLimit = limits.Value.TrustedProxies;
                forwarded.KnownIPNetworks.Clear();
                forwarded.KnownProxies.Clear();
            });

        builder.Services.AddSingleton<DailyLimits>();
        builder.Services.AddSingleton<AddressBudgets>();
        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.GlobalLimiter = RequestLimits.Create();
            limiter.OnRejected = WriteRejectionAsync;
            limiter.AddPolicy(RateLimitPolicies.Uploads, context => CreateBudgetPartition(
                context,
                budgets => budgets.Uploads));
            limiter.AddPolicy(RateLimitPolicies.Collections, CreateCollectionPartition);
        });

        return builder;
    }

    /// <summary>An IPv6 visitor usually owns a whole /64, so that network counts as one client.</summary>
    internal static string DecideClientKey(IPAddress? address)
    {
        if (address is null) return UnknownClient;

        if (address.IsIPv4MappedToIPv6) return address.MapToIPv4().ToString();

        var bytes = address.GetAddressBytes();
        if (bytes.Length <= IPv6NetworkBytes) return address.ToString();

        return Convert.ToHexString(bytes, 0, IPv6NetworkBytes);
    }

    private static RateLimitPartition<string> CreateBudgetPartition(
        HttpContext context,
        Func<AddressBudgets, AddressBudget> selectBudget)
    {
        var budget = selectBudget(context.RequestServices.GetRequiredService<AddressBudgets>());

        return RateLimitPartition.Get(
            DecideClientKey(context.Connection.RemoteIpAddress),
            address => new BudgetRateLimiter(budget, address));
    }

    private static RateLimitPartition<string> CreateCollectionPartition(HttpContext context)
    {
        var limits = context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;

        return RateLimitPartition.GetSlidingWindowLimiter(
            DecideClientKey(context.Connection.RemoteIpAddress),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = limits.CollectionsPerHour,
                Window = Window,
                SegmentsPerWindow = SegmentsPerWindow,
            });
    }

    /// <summary>A 429 that says when to try again.</summary>
    internal static ProblemHttpResult CreateRejection(
        HttpContext context,
        TimeSpan retryAfter,
        string code,
        string message)
    {
        context.Response.Headers.RetryAfter =
            Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        return ApiProblem.Create(StatusCodes.Status429TooManyRequests, code, message);
    }

    /// <summary>The refusal of a request that an <see cref="AddressBudget"/> or a policy did not let through.</summary>
    internal static ProblemHttpResult CreateRejection(HttpContext context, RateLimitLease lease)
    {
        // The sliding window limiter does not say when a permit returns, but it frees some with every segment.
        var retryAfter = lease.TryGetMetadata(MetadataName.RetryAfter, out var exactDelay)
            ? exactDelay
            : Window / SegmentsPerWindow;

        return CreateRejection(context, retryAfter, LimitedCode, "Too many requests. Try again later.");
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken) =>
        await CreateRejection(context.HttpContext, context.Lease).ExecuteAsync(context.HttpContext);
}
