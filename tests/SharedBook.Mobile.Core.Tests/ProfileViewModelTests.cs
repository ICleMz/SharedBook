using SharedBook.Mobile.Core.Appearance;
using SharedBook.Mobile.Core.Session;
using SharedBook.Mobile.Core.ViewModels;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>L'apparence dans le profil : le choix en cours est coché, et en changer l'applique tout de suite.</summary>
public sealed class ProfileViewModelTests
{
    [Fact]
    public void ShowsTheCurrentTheme()
    {
        var viewModel = CreateViewModel(new FakeThemeService { Choice = ThemeChoice.Dark });

        Assert.Equal([false, false, true], viewModel.ThemeOptions.Select(option => option.IsSelected));
        Assert.Contains("sombre", viewModel.ThemeDescription, StringComparison.Ordinal);
    }

    [Fact]
    public void ChoosingATheme_AppliesIt()
    {
        var theme = new FakeThemeService();
        var viewModel = CreateViewModel(theme);

        viewModel.SelectThemeCommand.Execute(viewModel.ThemeOptions.Single(option => option.Choice == ThemeChoice.Light));

        Assert.Equal([ThemeChoice.Light], theme.Applied);
        Assert.True(viewModel.ThemeOptions.Single(option => option.Choice == ThemeChoice.Light).IsSelected);
        Assert.False(viewModel.ThemeOptions.Single(option => option.Choice == ThemeChoice.System).IsSelected);
    }

    private static ProfileViewModel CreateViewModel(IThemeService theme)
    {
        var clock = new ManualTimeProvider(Now);
        var session = new SessionManager(new FakeAuthApi(clock), new InMemorySessionStore(), clock);
        return new ProfileViewModel(new FakeApiClient(), session, theme);
    }

    private sealed class FakeThemeService : IThemeService
    {
        public ThemeChoice Choice { get; set; } = ThemeChoice.System;

        public List<ThemeChoice> Applied { get; } = [];

        public void Apply(ThemeChoice choice)
        {
            Applied.Add(choice);
            Choice = choice;
        }
    }
}
