using ETOP.Application.IAM.DTOs;
using MediatR;

namespace ETOP.Application.IAM.Queries.GetAllRoles;

public class GetAllRolesQuery : IRequest<List<RoleDto>>
{
}
