using MudBlazor;

namespace TasksApp.Components;

public static class AppTheme
{
    private static readonly string[] Sans = ["Outfit", "Segoe UI", "sans-serif"];
    private static readonly string[] Serif = ["Fraunces", "Georgia", "serif"];

    public static MudTheme Create() => new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1F6B5A",
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#C4A574",
            SecondaryContrastText = "#1F1A17",
            Background = "#F3EFE7",
            BackgroundGray = "#E7E1D6",
            Surface = "#FFFCF7",
            AppbarBackground = "#F3EFE7",
            AppbarText = "#1F1A17",
            DrawerBackground = "#FFFCF7",
            TextPrimary = "#1F1A17",
            TextSecondary = "#6B6258",
            TextDisabled = "#A3988C",
            ActionDefault = "#6B6258",
            LinesDefault = "#E4DCD0",
            Divider = "#E4DCD0",
            TableLines = "#E4DCD0",
            Success = "#2E7D4F",
            Error = "#A33B32",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "18px",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Sans },
            H4 = new H4Typography
            {
                FontFamily = Serif,
                FontWeight = "560",
                FontSize = "2.75rem",
                LineHeight = "1.05",
                LetterSpacing = "-0.03em",
            },
            Body1 = new Body1Typography
            {
                FontFamily = Sans,
                FontSize = "1rem",
                LineHeight = "1.5",
            },
            Body2 = new Body2Typography { FontFamily = Sans },
            Button = new ButtonTypography
            {
                FontFamily = Sans,
                FontWeight = "600",
                TextTransform = "none",
                LetterSpacing = "0",
            },
            Overline = new OverlineTypography
            {
                FontFamily = Sans,
                FontWeight = "600",
                LetterSpacing = "0.16em",
            },
        },
    };
}
