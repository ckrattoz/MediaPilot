using System.Globalization;
using MediaPilot.Localization;

namespace MediaPilot.Core.Tests;

/// <summary>
/// Pins the user interface culture of the test to the primary language of the
/// application and restores it when the scope ends.
/// </summary>
/// <remarks>
/// The strings of the interface are resolved with the current user interface
/// culture, so a test that asserts them has to say which culture it expects.
/// Without that, the test passes only on a machine whose language is the
/// primary one, and it fails on the continuous integration, whose runner
/// speaks English.
/// </remarks>
internal sealed class PrimaryLanguageScope : IDisposable
{
    private readonly CultureInfo _previous;

    /// <summary>
    /// Initializes the scope and applies the primary language.
    /// </summary>
    internal PrimaryLanguageScope()
    {
        _previous = CultureInfo.CurrentUICulture;

        CultureInfo.CurrentUICulture = new CultureInfo(CultureProvider.PrimaryLanguage);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _previous;
    }
}
