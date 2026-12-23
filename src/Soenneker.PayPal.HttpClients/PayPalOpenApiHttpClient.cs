using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.PayPal.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;
using Soenneker.Utils.HttpClientCache;

namespace Soenneker.PayPal.HttpClients;

/// <inheritdoc cref="IPayPalOpenApiHttpClient" />
public sealed class PayPalOpenApiHttpClient : IPayPalOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly string _clientId = HttpClientCacheKey.Create();

    private static readonly Uri _prodBaseAddress = new("https://api-m.paypal.com");

    public PayPalOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_clientId, _config, static config =>
        {
            string? baseUrl = config["PayPal:ClientBaseUrl"];
            string accessToken = config["PayPal:AccessToken"] ?? config.GetStringStrict("PayPal:ApiKey");
            string authHeaderName = config["PayPal:AuthHeaderName"] ?? "Authorization";
            string? template = config["PayPal:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? "Bearer " + accessToken : template.Replace("{token}", accessToken, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_clientId);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_clientId);
    }
}
