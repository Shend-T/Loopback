namespace backend.Auth;

public class SecurityOptions
{
    public int PasswordWorkFactor { get; set; } = 12;
    public int RefreshTokenDays { get; set; } = 7;
    public int InviteDays { get; set; } = 7;
}
