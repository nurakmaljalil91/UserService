using System.Net;
using System.Net.Http.Json;
using Domain.Common;

namespace IntegrationTests;

/// <summary>
/// Integration tests for the UserProfilesController covering the full CRUD flow.
/// </summary>
[Collection("Integration")]
public class UserProfilesControllerIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserProfilesControllerIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory used to create test clients.</param>
    public UserProfilesControllerIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Performs the owner's read and update flow for their own profile.
    /// </summary>
    [Fact]
    public async Task UserProfiles_OwnerFlow_Works()
    {
        var authenticated = await CreateAuthenticatedClientWithUserAsync();
        using var client = authenticated.Client;
        var userId = authenticated.UserId;

        // Creating a user already provisions a blank profile, so creating a second one must be rejected.
        var duplicateCreateResponse = await client.PostAsJsonAsync("/api/UserProfiles", new
        {
            DisplayName = "Integration Profile"
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateCreateResponse.StatusCode);

        var ownProfileResponse = await client.GetAsync("/api/UserProfiles/me");
        Assert.Equal(HttpStatusCode.OK, ownProfileResponse.StatusCode);
        var ownProfile = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(ownProfileResponse);
        var profileId = ownProfile.Data!.Id;

        var listResponse = await client.GetAsync("/api/UserProfiles?page=1&total=10");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listPayload = await ReadResponseAsync<BaseResponse<PaginatedResponse<UserProfileResponse>>>(listResponse);
        var listed = Assert.Single(listPayload.Data!.Items!);
        Assert.Equal(profileId, listed.Id);

        var getResponse = await client.GetAsync($"/api/UserProfiles/{profileId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(getResponse);
        Assert.Equal(userId, fetched.Data!.UserId);

        var updateResponse = await client.PatchAsync($"/api/UserProfiles/{profileId}", JsonContent.Create(new
        {
            DisplayName = "Integration Profile Updated",
            Bio = "Integration bio updated",
            DateOfBirth = "1996-03-04"
        }));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(updateResponse);
        Assert.Equal("Integration Profile Updated", updated.Data!.DisplayName);
        Assert.Equal("1996-03-04", updated.Data!.DateOfBirth);
    }

    /// <summary>
    /// Ensures a user cannot list, read, update or delete another user's profile.
    /// </summary>
    [Fact]
    public async Task UserProfiles_OtherUser_CannotReadOrModify()
    {
        var owner = await CreateAuthenticatedClientWithUserAsync();
        using var ownerClient = owner.Client;
        using var otherClient = await CreateAuthenticatedClientAsync();

        var ownerProfile = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(
            await ownerClient.GetAsync("/api/UserProfiles/me"));
        var profileId = ownerProfile.Data!.Id;
        var seed = await ownerClient.PatchAsync($"/api/UserProfiles/{profileId}", JsonContent.Create(new { Bio = "Owner bio" }));
        Assert.Equal(HttpStatusCode.OK, seed.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/UserProfiles/{profileId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PatchAsync(
            $"/api/UserProfiles/{profileId}", JsonContent.Create(new { Bio = "Hijacked" }))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.DeleteAsync($"/api/UserProfiles/{profileId}")).StatusCode);

        var otherList = await ReadResponseAsync<BaseResponse<PaginatedResponse<UserProfileResponse>>>(
            await otherClient.GetAsync("/api/UserProfiles?page=1&total=100"));
        Assert.DoesNotContain(otherList.Data!.Items!, profile => profile.Id == profileId);

        var unchanged = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(
            await ownerClient.GetAsync("/api/UserProfiles/me"));
        Assert.Equal(profileId, unchanged.Data!.Id);
        Assert.Equal("Owner bio", unchanged.Data!.Bio);
    }

    /// <summary>
    /// Ensures the current user's profile can be retrieved via the me route.
    /// </summary>
    [Fact]
    public async Task GetMyProfile_ReturnsCurrentUserProfile()
    {
        var authenticated = await CreateAuthenticatedClientWithUserAsync();
        using var client = authenticated.Client;
        var userId = authenticated.UserId;

        var initialResponse = await client.GetAsync("/api/UserProfiles/me");
        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);
        var initialProfile = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(initialResponse);
        var updateResponse = await client.PatchAsync($"/api/UserProfiles/{initialProfile.Data!.Id}", JsonContent.Create(new
        {
            DisplayName = "Self Profile",
            Bio = "Current user profile"
        }));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var getResponse = await client.GetAsync("/api/UserProfiles/me");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var payload = await ReadResponseAsync<BaseResponse<UserProfileResponse>>(getResponse);
        Assert.True(payload.Success);
        Assert.Equal(userId, payload.Data!.UserId);
        Assert.Equal("Self Profile", payload.Data!.DisplayName);
    }
}
