using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Domain.Constants;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Api.Integration;

public partial class ProfileEndpointsTests : IClassFixture<ApiFactory>
{
    private const string ProfileUrl = "/api/profile";
    private const string AvatarUrl = "/api/profile/avatar";

    private readonly ApiFactory _factory;

    public ProfileEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task GetProfile_NoToken_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync(ProfileUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProfile_UserToken_ReturnsOwnProfileWithoutIdentityInternals()
    {
        var client = await UserClientAsync("profile-get@example.com");

        var response = await client.GetAsync(ProfileUrl);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(
            "id", "name", "email", "role", "bio", "phoneNumber", "avatarUrl", "createdAtUtc");
        body.GetProperty("email").GetString().Should().Be("profile-get@example.com");
        body.GetProperty("role").GetString().Should().Be(Roles.User);
    }

    [Fact]
    public async Task UpdateProfile_WithRoleAndEmailInBody_UpdatesOnlyEditableFields()
    {
        var client = await UserClientAsync("profile-escalate@example.com");

        var response = await client.PutAsJsonAsync(ProfileUrl, new
        {
            name = "Renamed",
            bio = "Hello",
            phoneNumber = "+1 555 010 0100",
            role = Roles.Admin,
            email = "someone-else@example.com",
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ProfileDto>();
        profile.Should().BeEquivalentTo(new
        {
            Name = "Renamed",
            Bio = "Hello",
            PhoneNumber = "+1 555 010 0100",
            Role = Roles.User,
            Email = "profile-escalate@example.com",
        });
    }

    [Fact]
    public async Task UpdateProfile_InvalidValues_Returns400WithFieldErrors()
    {
        var client = await UserClientAsync("profile-invalid@example.com");

        var response = await client.PutAsJsonAsync(ProfileUrl, new UpdateProfileRequest(string.Empty, null, "call me"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty(nameof(UpdateProfileRequest.Name), out _).Should().BeTrue();
        errors.GetProperty(nameof(UpdateProfileRequest.PhoneNumber))[0].GetString()
            .Should().Be(ErrorMessages.InvalidPhoneNumber);
    }

    [Fact]
    public async Task Avatar_UploadReplaceAndRemove_ServesOnlyTheCurrentPicture()
    {
        var client = await UserClientAsync("profile-avatar@example.com");

        var first = await UploadAsync(client, TestImages.Png(128, 128), "image/png", "me.png");
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        var firstUrl = (await first.Content.ReadFromJsonAsync<ProfileDto>())!.AvatarUrl;
        firstUrl.Should().MatchRegex("^/api/avatars/[0-9a-f]{32}\\.png$");

        var anonymous = await _factory.CreateClient().GetAsync(firstUrl);
        anonymous.StatusCode.Should().Be(HttpStatusCode.OK);
        (anonymous.Content.Headers.ContentType?.MediaType).Should().Be("image/png");
        anonymous.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");

        var second = await UploadAsync(client, TestImages.Jpeg(256, 128), "image/jpeg", "me.jpg");
        var secondUrl = (await second.Content.ReadFromJsonAsync<ProfileDto>())!.AvatarUrl;
        secondUrl.Should().EndWith(".jpg");
        (await _factory.CreateClient().GetAsync(firstUrl)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var removed = await client.DeleteAsync(AvatarUrl);
        (await removed.Content.ReadFromJsonAsync<ProfileDto>())!.AvatarUrl.Should().BeNull();
        (await _factory.CreateClient().GetAsync(secondUrl)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Avatar_CachedCopy_MustBeRevalidatedAndStopsWorkingOnceRemoved()
    {
        var client = await UserClientAsync("profile-avatar-cache@example.com");
        var uploaded = await UploadAsync(client, TestImages.Png(128, 128), "image/png", "me.png");
        var url = (await uploaded.Content.ReadFromJsonAsync<ProfileDto>())!.AvatarUrl!;

        var first = await _factory.CreateClient().GetAsync(url);
        first.Headers.CacheControl!.Private.Should().BeTrue();
        first.Headers.CacheControl.NoCache.Should().BeTrue();
        first.Headers.CacheControl.Public.Should().BeFalse();
        var etag = first.Headers.ETag!;

        var revalidate = new HttpRequestMessage(HttpMethod.Get, url);
        revalidate.Headers.IfNoneMatch.Add(etag);
        (await _factory.CreateClient().SendAsync(revalidate)).StatusCode.Should().Be(HttpStatusCode.NotModified);

        await client.DeleteAsync(AvatarUrl);
        var afterRemoval = new HttpRequestMessage(HttpMethod.Get, url);
        afterRemoval.Headers.IfNoneMatch.Add(etag);
        (await _factory.CreateClient().SendAsync(afterRemoval)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Avatar_ScriptDisguisedAsPng_Returns400AndStoresNothing()
    {
        var client = await UserClientAsync("profile-avatar-svg@example.com");

        var response = await UploadAsync(
            client,
            "<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"alert(1)\"/>"u8.ToArray(),
            "image/png",
            "avatar.png");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.GetProperty("File")[0].GetString().Should().Be(ErrorMessages.AvatarUnsupported);
        (await client.GetFromJsonAsync<ProfileDto>(ProfileUrl))!.AvatarUrl.Should().BeNull();
    }

    [Fact]
    public async Task Avatar_FileAboveSizeLimit_Returns400()
    {
        var client = await UserClientAsync("profile-avatar-large@example.com");
        var content = new byte[AvatarRules.MaxBytes + 1];
        TestImages.Png(128, 128).CopyTo(content, 0);

        var response = await UploadAsync(client, content, "image/png", "large.png");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Avatar_RequestAboveRequestLimit_IsRejected()
    {
        var client = await UserClientAsync("profile-avatar-huge@example.com");

        var response = await UploadAsync(client, new byte[3 * 1024 * 1024], "image/png", "huge.png");

        ((int)response.StatusCode).Should().BeOneOf(400, 413);
        (await client.GetFromJsonAsync<ProfileDto>(ProfileUrl))!.AvatarUrl.Should().BeNull();
    }

    [Theory]
    [InlineData("..%2F..%2Fappsettings.json")]
    [InlineData("0123456789abcdef0123456789abcdef.png")]
    public async Task GetAvatar_UnknownOrUnsafeName_Returns404(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var response = await _factory.CreateClient().GetAsync($"/api/avatars/{fileName}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangePassword_Valid_ReturnsNewTokenAndEndsTheOldSession()
    {
        var oldToken = await _factory.CreateUserAndLoginAsync("profile-password@example.com");

        var response = await _factory.CreateClientWithToken(oldToken)
            .PostAsJsonAsync($"{ProfileUrl}/password", new ChangePasswordRequest(ApiFactory.UserPassword, "N3w!Password"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var newToken = (await response.Content.ReadFromJsonAsync<LoginResponse>())!.AccessToken;
        (await _factory.CreateClientWithToken(oldToken).GetAsync(ProfileUrl))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _factory.CreateClientWithToken(newToken).GetAsync(ProfileUrl))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        await _factory.LoginAsync("profile-password@example.com", "N3w!Password");
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Returns400OnCurrentPassword()
    {
        var client = await UserClientAsync("profile-password-wrong@example.com");

        var response = await client.PostAsJsonAsync(
            $"{ProfileUrl}/password",
            new ChangePasswordRequest("Wr0ng!Pass", "N3w!Password"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.GetProperty(nameof(ChangePasswordRequest.CurrentPassword))[0].GetString()
            .Should().Be(ErrorMessages.IncorrectPassword);
    }

    [Fact]
    public async Task ChangeEmail_RequestThenConfirm_ChangesSignInEmailOnlyAfterConfirmation()
    {
        var client = await UserClientAsync("profile-email-old@example.com");

        var request = await client.PostAsJsonAsync(
            $"{ProfileUrl}/email",
            new ChangeEmailRequest("profile-email-new@example.com", ApiFactory.UserPassword));

        request.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await client.GetFromJsonAsync<ProfileDto>(ProfileUrl))!.Email.Should().Be("profile-email-old@example.com");

        var email = await _factory.Emails.WaitForEmailToAsync("profile-email-new@example.com");
        var link = ConfirmEmailLink().Match(email.TextBody);
        link.Success.Should().BeTrue();
        link.Groups["base"].Value.Should().Be(ApiFactory.FrontendOrigin);

        var confirm = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/confirm-email-change",
            new ConfirmEmailChangeRequest(
                Guid.Parse(link.Groups["userId"].Value),
                Uri.UnescapeDataString(link.Groups["email"].Value),
                Uri.UnescapeDataString(link.Groups["token"].Value)));

        confirm.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await _factory.LoginAsync("profile-email-new@example.com", ApiFactory.UserPassword);
    }

    [Fact]
    public async Task ChangeEmail_EmailOfAnotherAccount_Returns409()
    {
        await _factory.CreateUserAsync("profile-email-taken@example.com");
        var client = await UserClientAsync("profile-email-taker@example.com");

        var response = await client.PostAsJsonAsync(
            $"{ProfileUrl}/email",
            new ChangeEmailRequest("profile-email-taken@example.com", ApiFactory.UserPassword));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static async Task<HttpResponseMessage> UploadAsync(
        HttpClient client,
        byte[] content,
        string contentType,
        string fileName)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await client.PutAsync(AvatarUrl, form);
    }

    [GeneratedRegex(@"(?<base>\S+)/confirm-email#userId=(?<userId>[^&]+)&email=(?<email>[^&]+)&token=(?<token>\S+)")]
    private static partial Regex ConfirmEmailLink();

    private async Task<HttpClient> UserClientAsync(string email) =>
        _factory.CreateClientWithToken(await _factory.CreateUserAndLoginAsync(email));
}
