using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AsistenDosen.Maui.Models;

public class User
{
    [Key]
    [JsonPropertyName("user_ID")]
    public int UserId { get; set; }

    [JsonPropertyName("nama")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}

