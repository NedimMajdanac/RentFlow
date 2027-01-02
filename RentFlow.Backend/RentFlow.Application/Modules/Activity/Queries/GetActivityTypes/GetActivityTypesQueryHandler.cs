using RentFlow.Application.Modules.Activity.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Activity.Queries.GetActivityTypes
{
    public sealed class GetActivityTypesQueryHandler(IAppCurrentUser currentUser)
    : IRequestHandler<GetActivityTypesQuery, List<ActivityTypeDto>>
    {
        public Task<List<ActivityTypeDto>> Handle(GetActivityTypesQuery request, CancellationToken ct)
        {
            if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            return Task.FromResult(ActivityTypes.All
                .Select(t => new ActivityTypeDto { Value = t.Type.ToString(), Label = t.Label, Group = t.Group })
                .ToList());
        }
    }
}
