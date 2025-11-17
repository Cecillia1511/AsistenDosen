using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace LoginApp.Api.Models
{
    [Table("User")]
    public class User
    {
        [Key]
        public int User_ID { get; set; }
        public string Nama { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public string Password { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Role_ID { get; set; }    
    }

    public class UserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class UserDto
    {
        public int User_ID { get; set; }
        public string Nama { get; set; } = "";
        public string Username { get; set; } = "";
        public string PasswordMasked { get; set; } = "";
        public string Email { get; set; } = "";
        public string RoleName { get; set; } = "";
    }

    public class UserUpdateModel
    {
        public string Nama { get; set; }
        public string Username { get; set; }
        public string? Password { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
    }

    public class UserProfileResponse
    {
        public int StatusCode { get; set; }
        public string StatusMessage { get; set; }
        public UserProfileData Data { get; set; }
    }

    public class UserProfileData
    {
        public string Nama { get; set; }
        public string NIM { get; set; }
        public string Email { get; set; }
    }


}
