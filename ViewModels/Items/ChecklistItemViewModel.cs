using CommunityToolkit.Mvvm.ComponentModel;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using JpnPath.Core.Services;

namespace JPN_Path.ViewModels.Items;

/// <summary>
/// A checklist task shaped for display: localized text, a status label and an icon
/// so the requirement level is never communicated by colour alone.
/// </summary>
public sealed partial class ChecklistItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;

    public ChecklistItemViewModel(ChecklistItem item, ILocalizationService localization)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));

        IsCompleted = item.IsCompleted;
    }

    public ChecklistItem Item { get; }

    public int Id => Item.Id;

    [ObservableProperty]
    public partial bool IsCompleted { get; set; }

    /// <summary>
    /// A tick or an empty box. Used instead of a disabled CheckBox so the row can be
    /// tapped as a whole and the database stays the single source of truth.
    /// </summary>
    public string CompletedGlyph => IsCompleted ? "☑" : "☐";

    public string Title => _localization.Get(Item.TitleKey);

    public string Description => _localization.Get(Item.DescriptionKey);

    public string Reason => _localization.Get(Item.RequirementReasonKey);

    public RequirementLevel Level => Item.RequirementLevel;

    public string LevelText => _localization.GetEnumName(Item.RequirementLevel);

    /// <summary>
    /// A glyph paired with the level text. Status is never conveyed by colour on
    /// its own, so this reads correctly for a colour blind user.
    /// </summary>
    public string LevelGlyph => Item.RequirementLevel switch
    {
        RequirementLevel.Required => "❗",
        RequirementLevel.Conditional => "❓",
        RequirementLevel.ConfirmWithAuthority => "ℹ",
        RequirementLevel.Recommended => "☆",
        RequirementLevel.Optional => "○",
        _ => "–"
    };

    public bool IsMandatory =>
        Item.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional;

    public bool NotApplicable => Item.RequirementLevel == RequirementLevel.NotApplicable;

    public bool HasDocument => Item.DocumentDefinitionId.HasValue;

    public int? DocumentDefinitionId => Item.DocumentDefinitionId;

    partial void OnIsCompletedChanged(bool value) => OnPropertyChanged(nameof(CompletedGlyph));

    public string AccessibilityDescription =>
        $"{Title}. {LevelText}. {(IsCompleted ? _localization.Get(LocalizationKeys.Action_MarkComplete) : _localization.Get(LocalizationKeys.Checklist_FilterOutstanding))}";
}
