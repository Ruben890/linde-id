namespace Auth.Application.DTOs.Authentication;

public sealed record PasswordChangeRequest(string CurrentPassword, string NewPassword);
