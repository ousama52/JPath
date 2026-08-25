namespace JpnPath.Core.Domain.Enums;

/// <summary>Lifecycle state of a document the user actually holds.</summary>
public enum DocumentStatus
{
    NotStarted = 0,
    Preparing = 1,
    Ready = 2,
    Submitted = 3,
    Processing = 4,
    Approved = 5,
    AdditionalInformationRequired = 6,
    Resubmitted = 7,
    Rejected = 8,
    Expired = 9,
    NotApplicable = 10
}
