using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ragtime.Api.Http;

/// <summary>
/// Limits per client address, because a visitor can drop the session cookie at will, and daily limits over all of
/// them, because addresses are cheap too.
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
        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.OnRejected = WriteRejectionAsync;
            limiter.AddPolicy(RateLimitPolicies.Questions, context => CreatePartition(
                context,
                limits => limits.QuestionsPerHour,
                daily => daily.Questions));
            limiter.AddPolicy(RateLimitPolicies.Uploads, context => CreatePartition(
                context,
                limits => limits.UploadsPerHour,
                daily => daily.Uploads));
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

    private static RateLimitPartition<string> CreatePartition(
        HttpContext context,
        Func<RateLimitOptions, int> selectLimit,
        Func<DailyLimits, RateLimiter> selectTotal)
    {
        var limits = context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;
        var total = selectTotal(context.RequestServices.GetRequiredService<DailyLimits>());

        return RateLimitPartition.Get(
            DecideClientKey(context.Connection.RemoteIpAddress),
            _ => new ClientAndTotalRateLimiter(
                new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = selectLimit(limits),
                    Window = Window,
                    SegmentsPerWindow = SegmentsPerWindow,
                    // The partitioned limiter replenishes all clients from one timer.
                    AutoReplenishment = false,
                }),
                total));
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        // The sliding window limiter does not say when a permit returns, but it frees some with every segment.
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var exactDelay)
            ? exactDelay
            : Window / SegmentsPerWindow;
        context.HttpContext.Response.Headers.RetryAfter =
            Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        await ApiProblem
            .Create(StatusCodes.Status429TooManyRequests, LimitedCode, "Too many requests. Try again later.")
            .ExecuteAsync(context.HttpContext);
    }
}
