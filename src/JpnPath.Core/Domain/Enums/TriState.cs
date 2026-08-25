namespace JpnPath.Core.Domain.Enums;

/// <summary>
/// A yes/no answer that also allows "I don't know". The application must never
/// force an arbitrary selection for information the user does not have.
/// </summary>
public enum TriState
{
    Unknown = 0,
    Yes = 1,
    No = 2
}
