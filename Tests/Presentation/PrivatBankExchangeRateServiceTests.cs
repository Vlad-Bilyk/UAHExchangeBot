using Presentation.Services;
using System.Globalization;
using System.Net;
using Tests.Helpers;

namespace Tests.Presentation;

public class PrivatBankExchangeRateServiceTests
{
    private sealed class TestContext
    {
        public TestHttpMessageHandler Handler { get; init; } = null!;
        public PrivatBankExchangeRateService Service { get; init; } = null!;
        public DateOnly Date { get; init; } = new(2024, 1, 2);
        public CancellationTokenSource CancellationTokenSource { get; init; } = new();
    }

    private static TestContext CreateTestContext(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var handler = new TestHttpMessageHandler((_, _) =>
            Task.FromResult(TestHttpMessageHandler.JsonResponse(json, statusCode)));

        var client = new HttpClient(handler, disposeHandler: true);
        var service = new PrivatBankExchangeRateService(client);

        return new TestContext
        {
            Handler = handler,
            Service = service,
            CancellationTokenSource = new CancellationTokenSource()
        };
    }

    #region GetRateAsync Tests

    [Fact]
    public async Task GetRateAsync_CurrencyExists_ReturnsExchangeRate()
    {
        // Arrange
        const string json = """
        {
            "exchangeRate": [
                {
                    "baseCurrency": "UAH",
                    "currency": "USD",
                    "saleRateNB": 27.5,
                    "purchaseRateNB": 27.5,
                    "saleRate": 27.8,
                    "purchaseRate": 27.0
                },
                {
                    "baseCurrency": "UAH",
                    "currency": "EUR",
                    "saleRateNB": 32.5,
                    "purchaseRateNB": 32.5,
                    "saleRate": 32.8,
                    "purchaseRate": 32.0
                }
            ]
        }
        """;

        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("USD", result.Currency);
        Assert.Equal(27.8m, result.SaleRate);
        Assert.Equal(27.0m, result.PurchaseRate);
        Assert.Equal(27.5m, result.SaleRateNB);
        Assert.Equal(27.5m, result.PurchaseRateNB);
        Assert.Contains("date=02.01.2024", ctx.Handler.LastRequestMessage!.RequestUri!.ToString());
    }

    [Fact]
    public async Task GetRateAsync_CurrencyMissing_ReturnsNull()
    {
        // Arrange
        const string json = """
        {
            "exchangeRate": [
                {
                    "baseCurrency": "UAH",
                    "currency": "EUR"
                }
            ]
        }
        """;

        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetRateAsync_ExchangeRateNull_ReturnsNull()
    {
        // Arrange
        const string json = """
        {
            "exchangeRate": null
        }
        """;

        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetRateAsync_ExchangeRateEmpty_ReturnsNull()
    {
        // Arrange
        const string json = """
        {
            "exchangeRate": []
        }
        """;

        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetRateAsync_NullCurrencies_IgnoresInvalidItems()
    {
        // Arrange
        const string json = """
        {
            "exchangeRate": [
                {
                    "baseCurrency": "UAH",
                    "currency": null
                },
                {
                    "baseCurrency": "UAH",
                    "currency": ""
                },
                {
                    "baseCurrency": "UAH",
                    "currency": "USD",
                    "saleRateNB": 27.5
                }
            ]
        }
        """;

        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("USD", result.Currency);
    }

    [Fact]
    public async Task GetRateAsync_DifferentCulture_UsesInvariantDateFormat()
    {
        var prev = CultureInfo.CurrentCulture;
        try
        {
            // Arrange
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            const string json = """{ "exhangeRate": [] }""";
            var ctx = CreateTestContext(json);

            // Act
            await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token);

            // Assert
            Assert.NotNull(ctx.Handler.LastRequestMessage);
            Assert.NotNull(ctx.Handler.LastRequestMessage.RequestUri);
            Assert.Contains("date=02.01.2024", ctx.Handler.LastRequestMessage!.RequestUri!.ToString());

        }
        finally
        {
            CultureInfo.CurrentCulture = prev;
        }
    }

    [Fact]
    public async Task GetRateAsync_NullCurrency_ThrowsArgumentNullException()
    {
        // Arrange
        var ctx = CreateTestContext("{}");

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await ctx.Service.GetRateAsync(null!, ctx.Date, ctx.CancellationTokenSource.Token));
    }

    [Fact]
    public async Task GetRateAsync_HttpError_ThrowsHttpRequestException()
    {
        // Arrange
        const string json = """{ }""";
        var ctx = CreateTestContext(json, HttpStatusCode.InternalServerError);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(async () =>
            await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token));
    }

    [Fact]
    public async Task GetRateAsync_InvalidJson_ThrowsJsonException()
    {
        // Arrange
        const string json = """{ invalid json }""";
        var ctx = CreateTestContext(json);

        // Act & Assert
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(async () =>
            await ctx.Service.GetRateAsync("USD", ctx.Date, ctx.CancellationTokenSource.Token));
    }

    [Fact]
    public async Task GetRateAsync_CancelledToken_ThrowsTaskCanceledException()
    {
        // Arrange
        const string json = """{ "exhangeRate": [] }""";

        var handler = new TestHttpMessageHandler(async (_, token) =>
        {
            await Task.Delay(50, token);
            return TestHttpMessageHandler.JsonResponse(json);
        });

        var client = new HttpClient(handler, disposeHandler: true);
        var service = new PrivatBankExchangeRateService(client);
        var cts = new CancellationTokenSource(10);
        var date = new DateOnly(2024, 1, 2);

        // Act & Assert
        await Assert.ThrowsAsync<TaskCanceledException>(async () =>
            await service.GetRateAsync("USD", date, cts.Token));
        cts.Dispose();
    }

    #endregion


    #region GetAvailableCurrenciesAsync Tests

    [Fact]
    public async Task GetAvailableCurrenciesAsync_ValidResponse_ReturnsUppercaseDistinctCurrencies()
    {
        // Arrange
        const string json = """
        {
            "exchangeRate": [
                { "currency": "USD" },
                { "currency": "EUR" },
                { "currency": "GBP" }
            ]
        }
        """;

        var ctx = CreateTestContext(json);
        var expected = new HashSet<string> { "USD", "EUR", "GBP" };

        // Act
        var result = await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_NoData_ReturnEmptySet()
    {
        // Arrange
        const string json = """{ "exchangeRate": [] }""";
        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_ExchangeRateNull_ReturnsEmptySet()
    {
        // Arrange
        const string json = """{ "exchangeRate": null }""";
        var ctx = CreateTestContext(json);

        // Act
        var result = await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_UsesTodayDate_InInvariantFormat()
    {
        // Arrange
        const string json = """{ "exchangeRate": [] }""";
        var ctx = CreateTestContext(json);

        var expectedDate = DateOnly.FromDateTime(DateTime.UtcNow)
            .ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

        // Act
        _ = await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token);

        // Assert
        Assert.NotNull(ctx.Handler.LastRequestMessage);
        Assert.NotNull(ctx.Handler.LastRequestMessage.RequestUri);
        Assert.Contains($"date={expectedDate}", ctx.Handler.LastRequestMessage.RequestUri.ToString());
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_DifferentCulture_UsesInvariantDateFormat()
    {
        var prev = CultureInfo.CurrentCulture;
        try
        {
            // Arrange
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            const string json = """{ "exhangeRate": [] }""";
            var ctx = CreateTestContext(json);

            var expectedDate = DateOnly.FromDateTime(DateTime.UtcNow)
                .ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

            // Act
            _ = await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token);

            // Assert
            Assert.NotNull(ctx.Handler.LastRequestMessage);
            Assert.NotNull(ctx.Handler.LastRequestMessage.RequestUri);
            Assert.Contains($"date={expectedDate}", ctx.Handler.LastRequestMessage!.RequestUri!.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = prev;
        }
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_HttpError_ThrowsHttpRequestException()
    {
        // Arrange
        const string json = """{ }""";
        var ctx = CreateTestContext(json, HttpStatusCode.InternalServerError);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(async () =>
            await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token));
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_InvalidJson_ThrowsJsonException()
    {
        // Arrange
        const string json = """{ invalid json }""";
        var ctx = CreateTestContext(json);

        // Act & Assert
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(async () =>
            await ctx.Service.GetAvailableCurrenciesAsync(ctx.CancellationTokenSource.Token));
    }

    [Fact]
    public async Task GetAvailableCurrenciesAsync_CancelledToken_ThrowsTaskCanceledException()
    {
        // Arrange
        const string json = """{ "exhangeRate": [] }""";
        var handler = new TestHttpMessageHandler(async (_, token) =>
        {
            await Task.Delay(50, token);
            return TestHttpMessageHandler.JsonResponse(json);
        });
        var client = new HttpClient(handler, disposeHandler: true);
        var service = new PrivatBankExchangeRateService(client);
        var cts = new CancellationTokenSource(10);

        // Act & Assert
        await Assert.ThrowsAsync<TaskCanceledException>(async () =>
            await service.GetAvailableCurrenciesAsync(cts.Token));
        cts.Dispose();
    }

    #endregion
}
