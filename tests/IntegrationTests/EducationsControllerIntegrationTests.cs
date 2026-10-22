using System.Net;
using System.Net.Http.Json;
using Domain.Common;

namespace IntegrationTests;

/// <summary>
/// Integration tests for the EducationsController covering CRUD and ownership scoping.
/// </summary>
[Collection("Integration")]
public class EducationsControllerIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EducationsControllerIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory used to create test clients.</param>
    public EducationsControllerIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Performs the owner's full create, list, read, update and delete flow through the me route.
    /// </summary>
    [Fact]
    public async Task Educations_OwnerFullFlow_Works()
    {
        var authenticated = await CreateAuthenticatedClientWithUserAsync();
        using var client = authenticated.Client;

        var createResponse = await client.PostAsJsonAsync("/api/Educations", new { Institution = "Cerxos Academy", Degree = "BSc", StartDate = "2015-09-01", EndDate = "2019-06-30" });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await ReadResponseAsync<BaseResponse<CareerRecordResponse>>(createResponse);
        Assert.True(created.Success);
        Assert.Equal(authenticated.UserId, created.Data!.UserId);
        var id = created.Data.Id;

        var list = await ReadResponseAsync<BaseResponse<List<CareerRecordResponse>>>(await client.GetAsync("/api/Educations/me"));
        Assert.Equal(id, Assert.Single(list.Data!).Id);

        var getResponse = await client.GetAsync($"/api/Educations/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updateResponse = await client.PutAsJsonAsync($"/api/Educations/{id}", new { Grade = "First class" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadResponseAsync<BaseResponse<CareerRecordResponse>>(updateResponse);
        Assert.True(updated.Success);
        Assert.Equal("2019-06-30", updated.Data!.EndDate);

        var deleteResponse = await client.DeleteAsync($"/api/Educations/{id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        var afterDelete = await ReadResponseAsync<BaseResponse<List<CareerRecordResponse>>>(await client.GetAsync("/api/Educations/me"));
        Assert.Empty(afterDelete.Data!);
    }

    /// <summary>
    /// Ensures another user can neither see nor change the owner's education records.
    /// </summary>
    [Fact]
    public async Task Educations_OtherUser_CannotReadOrModify()
    {
        var owner = await CreateAuthenticatedClientWithUserAsync();
        using var ownerClient = owner.Client;
        using var otherClient = await CreateAuthenticatedClientAsync();

        var created = await ReadResponseAsync<BaseResponse<CareerRecordResponse>>(
            await ownerClient.PostAsJsonAsync("/api/Educations", new { Institution = "Cerxos Academy", Degree = "BSc", StartDate = "2015-09-01", EndDate = "2019-06-30" }));
        var id = created.Data!.Id;

        var otherList = await ReadResponseAsync<BaseResponse<List<CareerRecordResponse>>>(await otherClient.GetAsync("/api/Educations/me"));
        Assert.Empty(otherList.Data!);

        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/Educations/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PutAsJsonAsync($"/api/Educations/{id}", new { Grade = "First class" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.DeleteAsync($"/api/Educations/{id}")).StatusCode);

        var ownerList = await ReadResponseAsync<BaseResponse<List<CareerRecordResponse>>>(await ownerClient.GetAsync("/api/Educations/me"));
        Assert.Equal(id, Assert.Single(ownerList.Data!).Id);
    }

    /// <summary>
    /// Ensures a user id sent in the create body is ignored in favour of the caller.
    /// </summary>
    [Fact]
    public async Task Create_IgnoresUserIdInBody()
    {
        var owner = await CreateAuthenticatedClientWithUserAsync();
        using var ownerClient = owner.Client;
        var other = await CreateAuthenticatedClientWithUserAsync();
        using var otherClient = other.Client;

        var response = await ownerClient.PostAsJsonAsync("/api/Educations", new { UserId = other.UserId, Institution = "Cerxos Academy", Degree = "BSc", StartDate = "2015-09-01", EndDate = "2019-06-30" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadResponseAsync<BaseResponse<CareerRecordResponse>>(response);
        Assert.Equal(owner.UserId, created.Data!.UserId);

        var otherList = await ReadResponseAsync<BaseResponse<List<CareerRecordResponse>>>(await otherClient.GetAsync("/api/Educations/me"));
        Assert.Empty(otherList.Data!);
    }

    /// <summary>
    /// Ensures requests without a token are rejected and the per-user route no longer exists.
    /// </summary>
    [Fact]
    public async Task UnauthenticatedAndLegacyRoutes_AreRejected()
    {
        using var anonymous = CreateClient();
        var anonymousCreate = await anonymous.PostAsJsonAsync("/api/Educations", new { Institution = "Cerxos Academy", Degree = "BSc", StartDate = "2015-09-01", EndDate = "2019-06-30" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousCreate.StatusCode);

        var authenticated = await CreateAuthenticatedClientWithUserAsync();
        using var client = authenticated.Client;
        var legacy = await client.GetAsync($"/api/Educations/user/{authenticated.UserId}");
        Assert.Equal(HttpStatusCode.NotFound, legacy.StatusCode);
    }
}
