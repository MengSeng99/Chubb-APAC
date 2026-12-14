using Claims.Domain.Common;
using Claims.Domain.Enums;
using Claims.Domain.Exceptions;

namespace Claims.Domain.Claims;

public sealed class InformationRequest : Entity
{
    private InformationRequest()
    {
    }

    public Guid ClaimId { get; private set; }
    public Guid RequestedById { get; private set; }
    public string Question { get; private set; } = string.Empty;
    public DateTime RequestedAtUtc { get; private set; }
    public string? Response { get; private set; }
    public Guid? RespondedById { get; private set; }
    public DateTime? RespondedAtUtc { get; private set; }
    public InformationRequestStatus Status { get; private set; } = InformationRequestStatus.Pending;

    internal static InformationRequest Create(
        Guid claimId,
        Guid requestedById,
        string question,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(question) || question.Trim().Length < 10)
        {
            throw new DomainException("The information request must ask a clear question (at least 10 characters).");
        }

        return new InformationRequest
        {
            ClaimId = claimId,
            RequestedById = requestedById,
            Question = question.Trim(),
            RequestedAtUtc = nowUtc,
            Status = InformationRequestStatus.Pending
        };
    }

    internal void Respond(Guid respondedById, string response, DateTime nowUtc)
    {
        if (Status == InformationRequestStatus.Responded)
        {
            throw new DomainException("This information request has already been answered.");
        }

        if (string.IsNullOrWhiteSpace(response) || response.Trim().Length < 5)
        {
            throw new DomainException("The response must be at least 5 characters long.");
        }

        Response = response.Trim();
        RespondedById = respondedById;
        RespondedAtUtc = nowUtc;
        Status = InformationRequestStatus.Responded;
    }
}
