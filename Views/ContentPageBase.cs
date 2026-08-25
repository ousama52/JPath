using JPN_Path.ViewModels;

namespace JPN_Path.Views;

/// <summary>
/// Wires a page to its ViewModel and forwards the appearing event, so no page needs
/// code-behind just to load its data. Code-behind stays free of business rules.
/// </summary>
public abstract class ContentPageBase : ContentPage
{
    private CancellationTokenSource? _appearingTokenSource;

    protected ContentPageBase(BaseViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        BindingContext = viewModel;
    }

    protected BaseViewModel ViewModel { get; }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _appearingTokenSource?.Cancel();
        _appearingTokenSource?.Dispose();
        _appearingTokenSource = new CancellationTokenSource();

        var token = _appearingTokenSource.Token;

        // Loading is started, not awaited: the page is already on screen and the
        // ViewModel reports its own busy and error state.
        _ = ViewModel.OnAppearingAsync(token);
    }

    protected override void OnDisappearing()
    {
        // Cancels an in-flight load so navigating away does not keep working.
        _appearingTokenSource?.Cancel();

        base.OnDisappearing();
    }
}
