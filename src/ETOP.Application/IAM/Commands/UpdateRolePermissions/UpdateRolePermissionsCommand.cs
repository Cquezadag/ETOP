using MediatR;
using System.Text.Json.Serialization;

namespace ETOP.Application.IAM.Commands.UpdateRolePermissions;

public class UpdateRolePermissionsCommand : IRequest
{
    [JsonIgnore]
    public Guid RoleId { get; set; }
    
    public List<string> Permissions { get; set; } = new();
}
