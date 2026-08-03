using ETOP.Application.IAM.DTOs;
using MediatR;

namespace ETOP.Application.IAM.Queries.GetAllPermissions;

public class GetAllPermissionsQuery : IRequest<List<PermissionDto>>
{
}
