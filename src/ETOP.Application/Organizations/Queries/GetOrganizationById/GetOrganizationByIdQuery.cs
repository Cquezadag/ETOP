using ETOP.Application.Organizations.DTOs;
using MediatR;

namespace ETOP.Application.Organizations.Queries.GetOrganizationById;

public class GetOrganizationByIdQuery : IRequest<OrganizationDto>
{
    public Guid Id { get; set; }
}
