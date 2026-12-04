using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Authentcation;

/// <summary><c>POST /api/auth/login</c> (contract M1 §2.1).</summary>
public class LoginDto
{
    /// <summary>Phone, user name or email, tried in that order.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string identifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "Common.Required")]
    public string password { get; set; } = string.Empty;

    /// <summary>«افتكرني»: the web refresh cookie survives closing the browser.</summary>
    public bool rememberMe { get; set; }

    /// <summary><c>web</c> (refresh token in an HttpOnly cookie) or <c>app</c> (in the body). Also shown as
    /// «آخر دخول» on screen 10.</summary>
    [EnumDataType(typeof(LoginClient))]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LoginClient client { get; set; } = LoginClient.Web;
}
