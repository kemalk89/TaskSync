using TaskSync.Domain.User;

namespace TaskSync.Controllers.Response;

public class UserResponse
{
    public string Id { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Picture { get; set; }
    public string? ExternalSource { get; set; }
    /// <summary>
    /// The selected language of the user. Example values: "de" or "en"
    /// </summary>
    public string? SelectedLanguage { get; set; }
    public IList<string>? Roles { get; set; }
    public DateTimeOffset CreatedDate { get; set; }
    public DateTimeOffset? ModifiedDate { get; set; }

    public UserResponse()
    {
        // Don't delete: Deserialization constructor
    }
    
    public UserResponse(User user)
    {
        Id = user.Id;
        Username = user.Username;
        Email = user.Email;
        Picture = user.Picture;
        CreatedDate = user.CreatedDate;
        ModifiedDate = user.ModifiedDate;
        ExternalSource = user.ExternalUserId != null && user.ExternalUserId.StartsWith("auth0") ? "auth0" : null;
        SelectedLanguage = user.SelectedLanguage;
        Roles = user.Roles;
    }
}
