#nullable enable
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Authentications.Models;
using Application.PersonalAccessTokens.Models;
using Domain.Common;

namespace IntegrationTests;

/// <summary>
/// End-to-end tests ensuring a user's preferences, addresses, languages, contact methods and consents
/// are only visible to and changeable by their owner.
/// </summary>
[Collection("Integration")]
public class PersonalDataOwnershipIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PersonalDataOwnershipIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory used to create test clients.</param>
    public PersonalDataOwnershipIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Gets the personal data resources under test: route, create body and a field update.
    /// </summary>
    public static TheoryData<string, string, string> Resources => new()
    {
        { "UserPreferences", """{"key":"ui.theme","value":"dark"}""", """{"value":"hijacked"}""" },
        { "Addresses", """{"line1":"1 Owner Street","city":"Kuala Lumpur"}""", """{"city":"Hijacked"}""" },
        { "Languages", """{"name":"Malay","level":"Native"}""", """{"name":"Hijacked"}""" },
        { "ContactMethods", """{"type":"email","value":"owner@example.com"}""", """{"value":"hijacked@example.com"}""" },
        { "Consents", """{"type":"terms","isGranted":true,"grantedAt":"2026-01-01T00:00:00Z","version":"1"}""", """{"version":"hijacked"}""" },
    };

    /// <summary>
    /// Ensures a record is owned by its creator even when the body names another user.
    /// </summary>
    /// <param name="resource">The controller route.</param>
    /// <param name="createBody">The JSON create body.</param>
    /// <param name="updateBody">The JSON update body (unused here).</param>
    [Theory]
    [MemberData(nameof(Resources))]
    public async Task Create_IgnoresUserIdInBody(string resource, string createBody, string updateBody)
    {
        _ = updateBody;
        var owner = await CreateAuthenticatedClientWithUserAsync();
        using var ownerClient = owner.Client;
        var other = await CreateAuthenticatedClientWithUserAsync();
        using var otherClient = other.Client;

        var created = await CreateAsync(ownerClient, resource, WithUserId(createBody, other.UserId));

        Assert.Equal(owner.UserId, created.GetProperty("userId").GetGuid());
        Assert.DoesNotContain(await ListIdsAsync(otherClient, $"/api/{resource}/me?page=1&total=100"), id => id == created.GetProperty("id").GetGuid());
    }

    /// <summary>
    /// Ensures another user gets 404 for get, update and delete, cannot list the record, and the record is unchanged.
    /// </summary>
    /// <param name="resource">The controller route.</param>
    /// <param name="createBody">The JSON create body.</param>
    /// <param name="updateBody">The JSON update body.</param>
    [Theory]
    [MemberData(nameof(Resources))]
    public async Task OtherUser_CannotReadListOrModify(string resource, string createBody, string updateBody)
    {
        var owner = await CreateAuthenticatedClientWithUserAsync();
        using var ownerClient = owner.Client;
        using var otherClient = await CreateAuthenticatedClientAsync();

        var created = await CreateAsync(ownerClient, resource, createBody);
        var id = created.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/{resource}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PatchAsync($"/api/{resource}/{id}", Json(updateBody))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.DeleteAsync($"/api/{resource}/{id}")).StatusCode);
        Assert.DoesNotContain(await ListIdsAsync(otherClient, $"/api/{resource}/me?page=1&total=100"), item => item == id);
        Assert.False((await otherClient.GetAsync($"/api/{resource}?userId={owner.UserId}&page=1&total=100")).IsSuccessStatusCode);

        var ownerView = await ownerClient.GetAsync($"/api/{resource}/{id}");
        Assert.Equal(HttpStatusCode.OK, ownerView.StatusCode);
        Assert.Equal(created.GetRawText(), (await ReadDataAsync(ownerView)).GetRawText());
    }

    /// <summary>
    /// Ensures the owner can list, read, update and delete their own record.
    /// </summary>
    /// <param name="resource">The controller route.</param>
    /// <param name="createBody">The JSON create body.</param>
    /// <param name="updateBody">The JSON update body.</param>
    [Theory]
    [MemberData(nameof(Resources))]
    public async Task Owner_CanListReadUpdateAndDelete(string resource, string createBody, string updateBody)
    {
        using var ownerClient = await CreateAuthenticatedClientAsync();

        var created = await CreateAsync(ownerClient, resource, createBody);
        var id = created.GetProperty("id").GetGuid();

        Assert.Contains(await ListIdsAsync(ownerClient, $"/api/{resource}/me?page=1&total=100"), item => item == id);
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.GetAsync($"/api/{resource}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.PatchAsync($"/api/{resource}/{id}", Json(updateBody))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.DeleteAsync($"/api/{resource}/{id}")).StatusCode);
        Assert.DoesNotContain(await ListIdsAsync(ownerClient, $"/api/{resource}/me?page=1&total=100"), item => item == id);
    }

    /// <summary>
    /// Ensures the former cross-user list routes no longer exist, with or without a user filter.
    /// </summary>
    /// <param name="resource">The controller route.</param>
    [Theory]
    [InlineData("UserProfiles")]
    [InlineData("UserPreferences")]
    [InlineData("Addresses")]
    [InlineData("Languages")]
    [InlineData("ContactMethods")]
    [InlineData("Consents")]
    public async Task ListAllRoutes_AreRemoved(string resource)
    {
        var caller = await CreateAuthenticatedClientWithUserAsync();
        using var client = caller.Client;

        Assert.False((await client.GetAsync($"/api/{resource}?page=1&total=10")).IsSuccessStatusCode);
        Assert.False((await client.GetAsync($"/api/{resource}?userId={caller.UserId}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/{resource}/me")).StatusCode);
    }

    /// <summary>
    /// Ensures a personal access token is bound to its owner: a token with users:read and users:write
    /// cannot read or change another user's consent or profile.
    /// </summary>
    [Fact]
    public async Task PersonalAccessToken_CannotReachAnotherUsersData()
    {
        using var victim = await CreateAuthenticatedClientAsync();
        var consent = await CreateAsync(victim, "Consents", """{"type":"terms","isGranted":true,"grantedAt":"2026-01-01T00:00:00Z","version":"1"}""");
        var consentId = consent.GetProperty("id").GetGuid();
        var profile = await ReadDataAsync(await victim.GetAsync("/api/UserProfiles/me"));
        var profileId = profile.GetProperty("id").GetGuid();

        using var attacker = await CreateAuthenticatedClientAsync();
        var createToken = await attacker.PostAsJsonAsync("/api/PersonalAccessTokens", new
        {
            Name = "Ownership check",
            Scopes = new[] { "users:read", "users:write" },
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        });
        Assert.Equal(HttpStatusCode.Created, createToken.StatusCode);
        var secret = (await ReadResponseAsync<BaseResponse<CreatedPersonalAccessTokenDto>>(createToken)).Data!.Token;

        using var scoped = CreateClient();
        scoped.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ExchangeAsync(secret));

        Assert.Equal(HttpStatusCode.NotFound, (await scoped.GetAsync($"/api/Consents/{consentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scoped.PatchAsync($"/api/Consents/{consentId}", Json("""{"version":"hijacked"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scoped.GetAsync($"/api/UserProfiles/{profileId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scoped.PatchAsync($"/api/UserProfiles/{profileId}", Json("""{"bio":"hijacked"}"""))).StatusCode);

        var consentAfter = await ReadDataAsync(await victim.GetAsync($"/api/Consents/{consentId}"));
        Assert.Equal("1", consentAfter.GetProperty("version").GetString());
        var profileAfter = await ReadDataAsync(await victim.GetAsync("/api/UserProfiles/me"));
        Assert.NotEqual("hijacked", profileAfter.GetProperty("bio").GetString());
    }

    private static StringContent Json(string body) => new(body, System.Text.Encoding.UTF8, "application/json");

    private static string WithUserId(string body, Guid userId)
        => body.TrimEnd('}') + $",\"userId\":\"{userId}\"}}";

    private static async Task<JsonElement> CreateAsync(HttpClient client, string resource, string body)
    {
        var response = await client.PostAsync($"/api/{resource}", Json(body));
        Assert.True(response.IsSuccessStatusCode, $"Create {resource} failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await ReadDataAsync(response);
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        var payload = await ReadResponseAsync<BaseResponse<JsonElement>>(response);
        Assert.True(payload.Success, payload.Message);
        return payload.Data;
    }

    private static async Task<List<Guid>> ListIdsAsync(HttpClient client, string url)
    {
        var data = await ReadDataAsync(await client.GetAsync(url));
        return data.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
    }

    private async Task<string> ExchangeAsync(string secret)
    {
        using var anonymous = CreateClient();
        var response = await anonymous.PostAsJsonAsync("/api/Authentications/token-exchange", new { Token = secret });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadResponseAsync<BaseResponse<TokenExchangeResponse>>(response)).Data!.Token;
    }
}
