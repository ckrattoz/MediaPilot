using System.IO;
using System.Windows.Media.Imaging;

namespace MediaPilot.Brand;

/// <summary>
/// The entry point of the brand generator.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Runs the generator.
    /// </summary>
    /// <param name="args">
    /// The first argument is the command: <c>sheet</c> writes the review
    /// sheets, <c>shapes</c> writes the sheet of the candidate geometries,
    /// <c>assets</c> writes the icon files, <c>installer</c> writes the images
    /// of the wizard and <c>store</c> writes the assets of the Microsoft Store.
    /// The second argument is the output directory, except for <c>assets</c> and
    /// <c>store</c>, which take the root of the repository.
    /// </param>
    /// <returns>The exit code of the process.</returns>
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Usage: MediaPilot.Brand <sheet|shapes|assets|installer|store> <output-directory>");
            return 1;
        }

        var command = args[0];
        var outputDirectory = Path.GetFullPath(args[1]);

        Directory.CreateDirectory(outputDirectory);

        switch (command)
        {
            case "sheet":
                WriteSheets(outputDirectory);
                return 0;

            case "shapes":
                WriteShapeSheet(outputDirectory);
                return 0;

            case "assets":
                WriteAssets(outputDirectory);
                return 0;

            case "installer":
                WriteInstallerArtwork(outputDirectory);
                return 0;

            case "store":
                WriteStoreAssets(outputDirectory);
                return 0;

            default:
                Console.Error.WriteLine($"Unknown command: {command}");
                return 1;
        }
    }

    /// <summary>
    /// Writes the review sheets of the mark.
    /// </summary>
    /// <param name="outputDirectory">The directory that receives the files.</param>
    private static void WriteSheets(string outputDirectory)
    {
        var current = LoadCurrentIcon();

        var sheet = BrandSheet.Build(BrandPalette.Explored, current);
        File.WriteAllBytes(Path.Combine(outputDirectory, "sheet.png"), sheet);

        var legibility = BrandSheet.BuildLegibilitySheet(BrandPalette.Explored, current);
        File.WriteAllBytes(Path.Combine(outputDirectory, "legibilidad.png"), legibility);

        Console.WriteLine($"Sheet: {Path.Combine(outputDirectory, "sheet.png")}");
        Console.WriteLine($"Legibilidad: {Path.Combine(outputDirectory, "legibilidad.png")}");
    }

    /// <summary>
    /// Writes the sheet that compares the candidate geometries of the small sizes.
    /// </summary>
    /// <param name="outputDirectory">The directory that receives the file.</param>
    private static void WriteShapeSheet(string outputDirectory)
    {
        var shapes = new List<(string, BrandShape, bool)>
        {
            ("Elegida · barra 26, hueco 30, punta 18", BrandShape.Bold, true),
            ("Punta viva, sin truncar", BrandShape.Bold with { TipTruncation = 0 }, true),
            ("Punta truncada 10", BrandShape.Bold with { TipTruncation = 10 }, true),
            ("Sin tile · solo la onda", BrandShape.Bold, false),
            ("Barras altas 68", BrandShape.Bold with { SideBarHeight = 68 }, true),
            ("Barras cortas 52", BrandShape.Bold with { SideBarHeight = 52 }, true),
            ("Sin desplazamiento", BrandShape.Bold with { SideBarOffset = 0 }, true),
            ("Hueco amplio 38", BrandShape.Bold with { BarGap = 38 }, true),
        };

        var sheet = ShapeSheet.Build(shapes);
        File.WriteAllBytes(Path.Combine(outputDirectory, "formas-16px.png"), sheet);

        Console.WriteLine($"Formas: {Path.Combine(outputDirectory, "formas-16px.png")}");
    }

    /// <summary>
    /// Writes the icon files of the application.
    /// </summary>
    /// <remarks>
    /// The icons travel to two places, and both are needed for a different
    /// reason: the notification area loads them from the file system, and the
    /// windows of the application take them from the resources of the assembly
    /// of the user interface.
    /// </remarks>
    /// <param name="repositoryRoot">The root of the repository.</param>
    private static void WriteAssets(string repositoryRoot)
    {
        var appIcons = Path.Combine(repositoryRoot, "src", "MediaPilot.App", "Resources", "Icons");
        var uiBrand = Path.Combine(repositoryRoot, "src", "MediaPilot.UI", "Resources", "Brand");

        Directory.CreateDirectory(appIcons);
        Directory.CreateDirectory(uiBrand);

        var active = IcoWriter.Build(BrandPalette.Active);
        File.WriteAllBytes(Path.Combine(appIcons, "active.ico"), active);

        var inactive = IcoWriter.Build(BrandPalette.Inactive);
        File.WriteAllBytes(Path.Combine(appIcons, "inactive.ico"), inactive);

        foreach (var size in new[] { 32, 64, 128, 256 })
        {
            var png = IconRenderer.EncodePng(IconRenderer.Render(BrandPalette.Active, size));
            File.WriteAllBytes(Path.Combine(uiBrand, $"mark-{size}.png"), png);
        }

        // The icon of the windows of the application.
        File.WriteAllBytes(Path.Combine(uiBrand, "MediaPilot.ico"), active);

        Console.WriteLine($"Tray icons: {appIcons}");
        Console.WriteLine($"Brand resources: {uiBrand}");
    }

    /// <summary>
    /// Writes the assets that the Microsoft Store asks for.
    /// </summary>
    /// <remarks>
    /// The package carries a set of logos that its manifest declares, and the
    /// listing of the Store carries an icon of its own. Both come from the
    /// same master of the mark, so they never drift apart.
    /// </remarks>
    /// <param name="repositoryRoot">The root of the repository.</param>
    private static void WriteStoreAssets(string repositoryRoot)
    {
        var packageAssets = Path.Combine(repositoryRoot, "packaging", "Assets");
        var listingAssets = Path.Combine(repositoryRoot, "store", "listing");

        Directory.CreateDirectory(packageAssets);
        Directory.CreateDirectory(listingAssets);

        // The logos of the package. The manifest declares them by name and the
        // name carries the size, so the two never have to be kept in sync by
        // hand.
        var logos = new (string Name, int Width, int Height, int Margin)[]
        {
            ("Square44x44Logo.png", 44, 44, 0),
            ("Square71x71Logo.png", 71, 71, 0),
            ("Square150x150Logo.png", 150, 150, 0),
            ("Square310x310Logo.png", 310, 310, 0),
            ("StoreLogo.png", 50, 50, 0),
            ("Wide310x150Logo.png", 310, 150, 15),
            ("SplashScreen.png", 620, 300, 30)
        };

        foreach (var logo in logos)
        {
            var image = logo.Width == logo.Height
                ? IconRenderer.Render(BrandPalette.Active, logo.Width)
                : IconRenderer.RenderCentered(BrandPalette.Active, logo.Width, logo.Height, logo.Margin);

            File.WriteAllBytes(Path.Combine(packageAssets, logo.Name), IconRenderer.EncodePng(image));
        }

        // The icon of the listing of the Store is a square of 512 pixels.
        var icon = IconRenderer.Render(BrandPalette.Active, 512);
        File.WriteAllBytes(Path.Combine(listingAssets, "icon-512.png"), IconRenderer.EncodePng(icon));

        // The icon of the application that the listing shows. The Store takes
        // this one over the icon of the package, so it is uploaded again. It
        // carries no text: the Store writes the name of the application next
        // to it.
        foreach (var size in new[] { 300, 150, 71 })
        {
            var listingIcon = IconRenderer.Render(BrandPalette.Active, size);
            File.WriteAllBytes(Path.Combine(listingAssets, $"icon-{size}.png"), IconRenderer.EncodePng(listingIcon));
        }

        // The artwork of the listing: the poster and the box. The Store writes
        // its own text over the bottom third of them, so they are composed
        // with the content in the two thirds above.
        var posters = new (string Name, int Width, int Height)[]
        {
            ("poster-720x1080.png", 720, 1080),
            ("poster-1440x2160.png", 1440, 2160),
        };

        foreach (var poster in posters)
        {
            File.WriteAllBytes(Path.Combine(listingAssets, poster.Name), StoreArtwork.BuildPoster(poster.Width, poster.Height));
        }

        var boxes = new (string Name, int Width, int Height)[]
        {
            ("box-1080x1080.png", 1080, 1080),
            ("box-2160x2160.png", 2160, 2160),
        };

        foreach (var box in boxes)
        {
            File.WriteAllBytes(Path.Combine(listingAssets, box.Name), StoreArtwork.BuildBox(box.Width, box.Height));
        }

        Console.WriteLine($"Package assets: {packageAssets}");
        Console.WriteLine($"Listing assets: {listingAssets}");
    }

    /// <summary>
    /// Writes the images of the installation wizard.
    /// </summary>
    /// <param name="outputDirectory">The directory that receives the files.</param>
    private static void WriteInstallerArtwork(string outputDirectory)
    {
        var welcome = InstallerArtwork.BuildWelcome();
        File.WriteAllBytes(Path.Combine(outputDirectory, "welcome.bmp"), welcome);

        var banner = InstallerArtwork.BuildBanner();
        File.WriteAllBytes(Path.Combine(outputDirectory, "banner.bmp"), banner);

        Console.WriteLine($"Installer artwork: {outputDirectory}");
    }

    /// <summary>
    /// Loads the icon that the application uses today, when it is available.
    /// </summary>
    /// <returns>
    /// The frames of the current icon, indexed by their size, or
    /// <see langword="null"/> when the file is not found.
    /// </returns>
    private static Dictionary<int, BitmapSource>? LoadCurrentIcon()
    {
        var path = FindRepositoryIcon();

        if (path is null)
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(path);
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

            var frames = new Dictionary<int, BitmapSource>();

            foreach (var frame in decoder.Frames)
            {
                frame.Freeze();
                frames[frame.PixelWidth] = frame;
            }

            return frames;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"The current icon could not be read: {exception.Message}");

            return null;
        }
    }

    /// <summary>
    /// Searches the icon of the application from the working directory upwards.
    /// </summary>
    /// <returns>The full path of the icon, or <see langword="null"/> when it is not found.</returns>
    private static string? FindRepositoryIcon()
    {
        var relative = Path.Combine(
            "src",
            "MediaPilot.App",
            "Resources",
            "Icons",
            "active.ico");

        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relative);

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
