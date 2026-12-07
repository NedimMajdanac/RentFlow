using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Queries.GetContractPdf;

/// <param name="ExpectedType">Set by the sales endpoint, so a rental can not be fetched through it (and vice versa).</param>
public sealed record GetContractPdfQuery(int ContractId, ContractType? ExpectedType = null) : IRequest<ContractPdfFile>;

