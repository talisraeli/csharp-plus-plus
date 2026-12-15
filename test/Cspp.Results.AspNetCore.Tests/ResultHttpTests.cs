using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Cspp.Results.AspNetCore;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Cspp.Results.AspNetCore.Tests;

/// <summary>
/// Tests for the minimal API responses of results, through a test server.
/// </summary>
public class ResultHttpTests
{
    private WebApplication app = null!;
    private HttpClient client = null!;

    [SetUp]
    public async Task SetUp()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        app = builder.Build();

        app.MapGet("/value", () => ((Result<int>)42).ToHttpResult());
        app.MapGet("/created", () => ((Result<int>)42).ToHttpResult(value => TypedResults.Created($"/value/{value}", value)));
        app.MapGet("/ok", () => ((Result)Result.Success).ToHttpResult());
        app.MapGet("/not-found", () => ((Result<int>)new NotFoundFailure("User.NotFound", "No such user.")).ToHttpResult());
        app.MapGet("/conflict", () => ((Result)new ConflictFailure("User.Duplicate", "Exists.")).ToHttpResult());
        app.MapGet("/unauthorized", () => ((Result)new UnauthorizedFailure("Auth.Required", "Sign in.")).ToHttpResult());
        app.MapGet("/validation", () => ((Result)ValidationFailure.ForField("Email", "Required.")).ToHttpResult());
        app.MapGet("/plain", () => ((Result)new Failure("Odd.Thing", "Something odd.")).ToHttpResult());
        app.MapGet("/exception", () => Result.Try(() => throw new InvalidOperationException("secret path /etc/x")).ToHttpResult());
        app.MapGet("/aggregate", () => Result.CombineAll(
            new NotFoundFailure("A.NotFound", "a"),
            new Failure("B.Other", "b")).ToHttpResult());
        app.MapGet("/aggregate-validation", () => Result.CombineAll(
            ValidationFailure.ForField("Name", "Empty."),
            ValidationFailure.ForField("Email", "Required."),
            ValidationFailure.ForField("Name", "Too short.")).ToHttpResult());

        RouteGroupBuilder group = app.MapGroup("/filtered").WithResultMapping();
        group.MapGet("/value", () => (Result<string>)"hello");
        group.MapGet("/task", async () =>
        {
            await Task.Yield();
            return (Result<int>)new NotFoundFailure("X.NotFound", "x");
        });
        group.MapGet("/none", () => (Result)Result.Success);
        group.MapGet("/failure", () => (Result)new ConflictFailure("X.Conflict", "x"));
        group.MapGet("/plain", () => "not a result");

        await app.StartAsync();
        client = app.GetTestClient();
    }

    [TearDown]
    public async Task TearDown()
    {
        client.Dispose();
        await app.DisposeAsync();
    }

    [Test]
    public async Task Success_OfValue_Returns200WithJson()
    {
        HttpResponseMessage response = await client.GetAsync("/value");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(await response.Content.ReadFromJsonAsync<int>(), Is.EqualTo(42));
        }
    }

    [Test]
    public async Task Success_WithCustomResponse_UsesIt()
    {
        HttpResponseMessage response = await client.GetAsync("/created");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(response.Headers.Location?.ToString(), Is.EqualTo("/value/42"));
        }
    }

    [Test]
    public async Task Success_OfNonGenericResult_Returns204()
    {
        HttpResponseMessage response = await client.GetAsync("/ok");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [TestCase("/not-found", HttpStatusCode.NotFound, "User.NotFound")]
    [TestCase("/conflict", HttpStatusCode.Conflict, "User.Duplicate")]
    [TestCase("/unauthorized", HttpStatusCode.Unauthorized, "Auth.Required")]
    [TestCase("/plain", HttpStatusCode.InternalServerError, "Odd.Thing")]
    public async Task Failure_MapsToProblemDetailsWithKindStatusAndCode(string path, HttpStatusCode status, string code)
    {
        HttpResponseMessage response = await client.GetAsync(path);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(status));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)status));
            Assert.That(problem.GetProperty("code").GetString(), Is.EqualTo(code));
        }
    }

    [Test]
    public async Task Failure_OfValidation_Returns400WithFieldErrors()
    {
        HttpResponseMessage response = await client.GetAsync("/validation");
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem.GetProperty("errors").GetProperty("Email")[0].GetString(), Is.EqualTo("Required."));
            Assert.That(problem.GetProperty("code").GetString(), Is.EqualTo("Validation.Failed"));
        }
    }

    [Test]
    public async Task Failure_OfException_Returns500WithoutTheExceptionMessage()
    {
        HttpResponseMessage response = await client.GetAsync("/exception");
        string body = await response.Content.ReadAsStringAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
            Assert.That(body, Does.Not.Contain("secret path"));
            Assert.That(body, Does.Contain("An unexpected error occurred."));
        }
    }

    [Test]
    public async Task Failure_OfAggregate_UsesFirstStatusAndListsFailures()
    {
        HttpResponseMessage response = await client.GetAsync("/aggregate");
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(problem.GetProperty("failures").GetArrayLength(), Is.EqualTo(2));
            Assert.That(problem.GetProperty("failures")[1].GetProperty("code").GetString(), Is.EqualTo("B.Other"));
        }
    }

    [Test]
    public async Task Failure_OfAggregateOfValidations_MergesTheFields()
    {
        HttpResponseMessage response = await client.GetAsync("/aggregate-validation");
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        JsonElement errors = problem.GetProperty("errors");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(errors.GetProperty("Name").GetArrayLength(), Is.EqualTo(2));
            Assert.That(errors.GetProperty("Email").GetArrayLength(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Filter_MapsEveryResultShape()
    {
        HttpResponseMessage value = await client.GetAsync("/filtered/value");
        HttpResponseMessage task = await client.GetAsync("/filtered/task");
        HttpResponseMessage none = await client.GetAsync("/filtered/none");
        HttpResponseMessage failure = await client.GetAsync("/filtered/failure");
        HttpResponseMessage plain = await client.GetAsync("/filtered/plain");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(value.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(await value.Content.ReadFromJsonAsync<string>(), Is.EqualTo("hello"));
            Assert.That(task.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(none.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(failure.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(await plain.Content.ReadAsStringAsync(), Is.EqualTo("not a result"));
        }
    }

    [Test]
    public void Metadata_OfResultHandler_DescribesSuccessAndProblemResponses()
    {
        Endpoint endpoint = FindEndpoint("/value");

        IReadOnlyList<IProducesResponseTypeMetadata> responses = endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(responses.Select(response => response.StatusCode), Is.EquivalentTo(new[] { 200, 400, 401, 404, 409, 500 }));
            Assert.That(responses.Single(response => response.StatusCode == 200).Type, Is.EqualTo(typeof(int)));
            Assert.That(
                responses.Single(response => response.StatusCode == 400).Type,
                Is.EqualTo(typeof(Microsoft.AspNetCore.Http.HttpValidationProblemDetails)));
        }
    }

    [Test]
    public void Metadata_OfNonGenericHandler_Describes204()
    {
        Endpoint endpoint = FindEndpoint("/ok");

        IReadOnlyList<IProducesResponseTypeMetadata> responses = endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();

        Assert.That(responses.Select(response => response.StatusCode), Does.Contain(204));
    }

    [Test]
    public void ToHttpResult_WithNullOnSuccess_ThrowsArgumentNullException()
    {
        Result<int> result = 1;

        Assert.That(() => result.ToHttpResult(null!), Throws.TypeOf<ArgumentNullException>());
    }

    private Endpoint FindEndpoint(string pattern)
    {
        return app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Single(endpoint => (endpoint as RouteEndpoint)?.RoutePattern.RawText == pattern);
    }
}