using MediatR;
using System.Text.Json.Serialization;

namespace ETOP.Application.IAM.Commands.UpdateUserPreferences;

public class UpdateUserPreferencesCommand : IRequest
{
    [JsonIgnore]
    public Guid UserId { get; set; }
    
    public string Theme { get; set; } = "system";
    public string Language { get; set; } = "en";
}
