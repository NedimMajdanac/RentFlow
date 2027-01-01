using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Settings.Common;

namespace RentFlow.Application.Modules.Settings.Queries.GetPreferences;

public sealed record GetPreferencesQuery : IRequest<PreferencesDto>;
