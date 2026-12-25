namespace Data.Dashboard.Domain;

public sealed class ApplicationUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string DisplayName { get; set; }
    public required string Email { get; set; }
    public UserRole Role { get; set; } = UserRole.Viewer;
    public bool SqlEditorAuthorized { get; set; }
    public bool IsActive { get; set; } = true;
}
