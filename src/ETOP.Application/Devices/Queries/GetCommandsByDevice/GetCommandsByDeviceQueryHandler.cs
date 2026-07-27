using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Devices.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Application.Devices.Queries.GetCommandsByDevice;

public class GetCommandsByDeviceQueryHandler : IRequestHandler<GetCommandsByDeviceQuery, List<CommandHistoryDto>>
{
    private readonly IApplicationDbContext _context;

    public GetCommandsByDeviceQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<CommandHistoryDto>> Handle(GetCommandsByDeviceQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Set<Command>()
            .Where(c => c.DeviceId == request.DeviceId && c.TenantId == request.TenantId);

        if (!string.IsNullOrEmpty(request.Status))
        {
            query = query.Where(c => c.Status.ToString() == request.Status);
        }

        var commands = await query
            .OrderByDescending(c => c.SentAt)
            .Take(request.Limit)
            .Select(c => new CommandHistoryDto
            {
                Id = c.Id,
                TenantId = c.TenantId,
                DeviceId = c.DeviceId,
                CommandType = c.CommandType,
                Status = c.Status.ToString(),
                SentAt = c.SentAt,
                StartedAt = c.StartedAt,
                CompletedAt = c.CompletedAt,
                ResultOutput = c.ResultOutput,
                ErrorMessage = c.ErrorMessage,
                ErrorCode = c.ErrorCode,
                ExecutionTime = c.ExecutionTime
            })
            .ToListAsync(cancellationToken);

        return commands;
    }
}
