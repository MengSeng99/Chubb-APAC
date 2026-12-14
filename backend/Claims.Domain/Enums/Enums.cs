namespace Claims.Domain.Enums;

/// <summary>Application roles. Stored as a string for readability and safe schema evolution.</summary>
public enum UserRole
{
    Claimant = 0,
    ClaimsOfficer = 1,
    Manager = 2
}

/// <summary>The six APAC markets supported by the demonstration platform.</summary>
public enum MarketCode
{
    AU = 0, // Australia
    SG = 1, // Singapore
    HK = 2, // Hong Kong
    MY = 3, // Malaysia
    TH = 4, // Thailand
    ID = 5  // Indonesia
}

public enum ClaimType
{
    Motor = 1,
    Property = 2
}

public enum ClaimStatus
{
    Submitted = 1,
    UnderReview = 2,
    InformationRequired = 3,
    Assessment = 4,
    Approved = 5,
    Rejected = 6,
    Settled = 7
}

public enum AssessmentRecommendation
{
    Approve = 1,
    Reject = 2
}

public enum DecisionType
{
    Approved = 1,
    Rejected = 2
}

public enum InformationRequestStatus
{
    Pending = 1,
    Responded = 2
}
