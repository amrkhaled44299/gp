using System.ComponentModel.DataAnnotations;

namespace ParkIQ.Api.DTOs;

public record RegisterRequest(
    [Required][MinLength(2)] string FullName,
    [Required][EmailAddress] string Email,
    [Required][MinLength(6)] string Password);

public record LoginRequest(
    [Required][EmailAddress] string Email,
    [Required] string Password);

public record AuthResponse(
    string Token,
    int UserId,
    string FullName,
    string Email,
    decimal WalletBalance);

public record UserProfileResponse(
    int UserId,
    string FullName,
    string Email,
    decimal WalletBalance);
