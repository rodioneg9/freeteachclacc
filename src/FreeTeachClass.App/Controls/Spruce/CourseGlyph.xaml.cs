using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace FreeTeachClass.App.Controls.Spruce;

/// <summary>
/// Deterministic course identity tile: 1–2 initials on a muted accent
/// background, derived from the course name. Always paired with the course
/// name text in pages (color never carries identity alone).
/// </summary>
public sealed partial class CourseGlyph : UserControl
{
    public static readonly DependencyProperty CourseNameProperty =
        DependencyProperty.Register(
            nameof(CourseName),
            typeof(string),
            typeof(CourseGlyph),
            new PropertyMetadata(string.Empty, OnCourseNameChanged));

    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(double),
            typeof(CourseGlyph),
            new PropertyMetadata(32d, OnSizeChanged));

    public CourseGlyph()
    {
        InitializeComponent();
        DataContext = this;
    }

    public string CourseName
    {
        get => (string)GetValue(CourseNameProperty);
        set => SetValue(CourseNameProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>One or two course initials for display inside the tile.</summary>
    public string Initials { get; private set; } = string.Empty;

    private static void OnCourseNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CourseGlyph self)
        {
            self.Initials = ComputeInitials(self.CourseName);
            self.UpdateAccent(self.CourseName);
        }
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CourseGlyph self)
        {
            self.UpdateSize(self.Size);
        }
    }

    private void UpdateSize(double size)
    {
        GlyphBorder.Width = size;
        GlyphBorder.Height = size;
        GlyphBorder.MinWidth = size;
        GlyphBorder.MinHeight = size;
        InitialsText.FontSize = Math.Max(8, size * 0.45);
    }

    private void UpdateAccent(string courseName)
    {
        var index = Math.Abs(courseName.GetHashCode()) % 8 + 1;
        var key = $"CourseAccent{index}";
        if (Microsoft.UI.Xaml.Application.Current.Resources[key] is SolidColorBrush source)
        {
            // Clone so per-theme brushes resolve against the live theme.
            GlyphBorder.Background = new SolidColorBrush(source.Color);
        }
    }

    private static string ComputeInitials(string? courseName)
    {
        if (string.IsNullOrWhiteSpace(courseName))
        {
            return "?";
        }

        var parts = courseName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return "?";
        }

        var chars = new char[Math.Min(2, parts.Length)];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = char.ToUpperInvariant(parts[i][0]);
        }

        return new string(chars);
    }
}
