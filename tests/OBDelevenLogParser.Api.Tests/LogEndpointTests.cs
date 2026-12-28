using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using OBDelevenLogParser.Api.Endpoints;

namespace OBDelevenLogParser.Api.Tests;

public class LogEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public LogEndpointTests(WebApplicationFactory<Program> factory) =>
        _client = factory.CreateClient();

    private record SummaryDto(string Id, string Car, int Year, int ModuleCount, int FaultCount);

    private static MultipartFormDataContent FormFile(string fileName, string text)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(text, Encoding.UTF8, "text/plain"), "file", fileName);
        return form;
    }

    private async Task<SummaryDto> UploadValidLogAsync(string fileName = "OBDeleven_Log.txt")
    {
        var response = await _client.PostAsync(
            "/api/logs", FormFile(fileName, TestLogFixture.ValidLog));

        response.EnsureSuccessStatusCode();
        var summary = await response.Content.ReadFromJsonAsync<SummaryDto>();
        Assert.NotNull(summary);
        return summary;
    }

    [Fact]
    public async Task Health_ReturnsOkWithCheckBreakdown()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var health = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", health.GetProperty("status").GetString());
        Assert.Equal("Healthy", health.GetProperty("checks").GetProperty("self").GetString());
    }

    [Fact]
    public async Task Upload_ValidLog_Returns201WithSummary()
    {
        var summary = await UploadValidLogAsync();

        Assert.False(string.IsNullOrWhiteSpace(summary.Id));
        Assert.Equal("Volkswagen Golf 7R", summary.Car);
        Assert.Equal(2018, summary.Year);
        Assert.Equal(1, summary.ModuleCount);
        Assert.Equal(1, summary.FaultCount);
    }

    [Theory]
    [InlineData("malware.exe")]
    [InlineData("notes.md")]
    [InlineData("no-extension")]
    public async Task Upload_UnsupportedExtension_Returns400(string fileName)
    {
        var response = await _client.PostAsync("/api/logs", FormFile(fileName, TestLogFixture.ValidLog));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_NonLogContent_Returns422()
    {
        var response = await _client.PostAsync(
            "/api/logs", FormFile("random.txt", "just some text, not a diagnostic export"));

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
    }

    [Fact]
    public async Task Upload_ThenGetById_RoundTripsTypedLog()
    {
        var summary = await UploadValidLogAsync();

        var log = await _client.GetFromJsonAsync<Dictionary<string, JsonElement>>(
            $"/api/logs/{summary.Id}");

        Assert.NotNull(log);
        Assert.Equal("Volkswagen Golf 7R", log["vehicle"].GetProperty("car").GetString());
        Assert.Equal("P008700", log["modules"]![0].GetProperty("faults")[0]
            .GetProperty("code").GetString());
    }

    [Fact]
    public async Task Timeline_ReturnsFlattenedEvents()
    {
        var summary = await UploadValidLogAsync();

        var timeline = await _client.GetFromJsonAsync<Dictionary<string, JsonElement>>(
            $"/api/logs/{summary.Id}/timeline");

        Assert.NotNull(timeline);
        Assert.Equal(1, timeline["count"]!.GetInt32());
        var ev = timeline["events"]![0];
        Assert.Equal("01 Engine", ev.GetProperty("moduleId").GetString());
        Assert.Equal("P008700", ev.GetProperty("code").GetString());
        Assert.Equal(436.0, ev.GetProperty("engineRpm").GetDouble());
    }

    [Fact]
    public async Task Upload_TooLarge_Returns413WithErrorBody()
    {
        var oversized = new string('x', (int)(LogEndpoints.MaxUploadBytes + 1));
        var response = await _client.PostAsync("/api/logs", FormFile("big.txt", oversized));

        Assert.Equal((HttpStatusCode)413, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.NotNull(error);
        Assert.False(string.IsNullOrWhiteSpace(error["error"]));
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        var response = await _client.GetAsync("/api/logs/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesLog()
    {
        var summary = await UploadValidLogAsync();

        var delete = await _client.DeleteAsync($"/api/logs/{summary.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await _client.GetAsync($"/api/logs/{summary.Id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task List_ContainsUploadedLog()
    {
        var summary = await UploadValidLogAsync();

        var list = await _client.GetFromJsonAsync<List<SummaryDto>>("/api/logs");

        Assert.NotNull(list);
        Assert.Contains(list, s => s.Id == summary.Id);
    }

    [Fact]
    public async Task Root_RedirectsToSwaggerUi()
    {
        // HttpClient follows redirects, so a 200 + Swagger UI markup from "/"
        // proves the root → /swagger redirect landed on the docs page.
        var response = await _client.GetAsync("/");

        Assert.True(response.IsSuccessStatusCode);
        Assert.Contains("swagger-ui", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Swagger_Page_ServesVendoredAssetsWithoutCdn()
    {
        var response = await _client.GetAsync("/swagger");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("/swagger/swagger-ui.css", html);
        Assert.Contains("/swagger/swagger-ui-bundle.js", html);
        Assert.DoesNotContain("unpkg.com", html);

        // The vendored assets themselves must actually be served.
        var css = await _client.GetAsync("/swagger/swagger-ui.css");
        Assert.True(css.IsSuccessStatusCode);
    }

    [Fact]
    public async Task OpenApi_Document_IsGzipCompressed_WhenClientSupportsIt()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/openapi/v1.json");
        request.Headers.AcceptEncoding.ParseAdd("gzip");

        var response = await _client.SendAsync(request);

        Assert.True(response.Content.Headers.Contains("Content-Encoding"));
        Assert.Equal("gzip", response.Content.Headers.GetValues("Content-Encoding").Single());
    }
}
