using CRMLight.Services.GoogleDrive;
using Google.Apis.Auth.OAuth2.Responses;

namespace CRMLight.Tests;

public class GoogleDriveBackupServiceTokenTests
{
    [Fact]
    public void PreserveRefreshToken_MissingRefreshToken_CopiesFromExisting()
    {
        var existing = new TokenResponse { RefreshToken = "rt_old" };
        var token = new TokenResponse();

        GoogleDriveBackupService.PreserveRefreshToken(token, existing);

        Assert.Equal("rt_old", token.RefreshToken);
    }

    [Fact]
    public void PreserveRefreshToken_RefreshTokenPresent_DoesNotOverwrite()
    {
        var existing = new TokenResponse { RefreshToken = "rt_old" };
        var token = new TokenResponse { RefreshToken = "rt_new" };

        GoogleDriveBackupService.PreserveRefreshToken(token, existing);

        Assert.Equal("rt_new", token.RefreshToken);
    }

    [Fact]
    public void PreserveRefreshToken_NoExistingRefreshToken_KeepsNull()
    {
        var existing = new TokenResponse();
        var token = new TokenResponse();

        GoogleDriveBackupService.PreserveRefreshToken(token, existing);

        Assert.Null(token.RefreshToken);
    }

    [Fact]
    public void PreserveRefreshToken_NullExistingToken_KeepsNull()
    {
        var token = new TokenResponse();

        GoogleDriveBackupService.PreserveRefreshToken(token, existingToken: null);

        Assert.Null(token.RefreshToken);
    }
}

