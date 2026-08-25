namespace JpnPath.Core.Domain.Enums;

/// <summary>
/// Employer category used by the Immigration Services Agency to decide which
/// employer-side documents accompany an application. "Unknown" is a valid answer:
/// the user is not forced to guess.
/// </summary>
public enum EmployerCategory
{
    Unknown = 0,
    Category1 = 1,
    Category2 = 2,
    Category3 = 3,
    Category4 = 4
}
