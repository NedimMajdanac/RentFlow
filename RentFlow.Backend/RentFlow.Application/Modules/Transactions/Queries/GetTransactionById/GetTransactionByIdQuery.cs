using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Transactions.Queries.GetTransactionById;

public sealed record GetTransactionByIdQuery(int Id) : IRequest<TransactionItemDto>;
