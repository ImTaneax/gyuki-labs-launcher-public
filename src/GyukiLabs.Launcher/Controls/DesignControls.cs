using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GyukiLabs.Launcher.Controls;

/// <summary>
/// A line icon of the design reference (24 x 24 view box, stroked 1.55, round caps), drawn at
/// <see cref="Size"/>. Geometries are the <c>Icon.*</c> resources of Themes/Theme.xaml.
/// </summary>
public sealed class Icon : Control
{
    static Icon() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Icon), new FrameworkPropertyMetadata(typeof(Icon)));

    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(Icon), new PropertyMetadata(null));

    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(nameof(Size), typeof(double), typeof(Icon), new PropertyMetadata(18.0));

    public static readonly DependencyProperty FilledProperty =
        DependencyProperty.Register(nameof(Filled), typeof(bool), typeof(Icon), new PropertyMetadata(false));

    public Geometry? Data { get => (Geometry?)GetValue(DataProperty); set => SetValue(DataProperty, value); }

    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>Filled shape (the play triangle) instead of a stroked line.</summary>
    public bool Filled { get => (bool)GetValue(FilledProperty); set => SetValue(FilledProperty, value); }
}

/// <summary>A button with a leading icon (the reference's <c>.btn</c> with an icon).</summary>
public sealed class IconButton : Button
{
    static IconButton() => DefaultStyleKeyProperty.OverrideMetadata(typeof(IconButton), new FrameworkPropertyMetadata(typeof(IconButton)));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(IconButton), new PropertyMetadata(null));

    public static readonly DependencyProperty IsPrimaryProperty =
        DependencyProperty.Register(nameof(IsPrimary), typeof(bool), typeof(IconButton), new PropertyMetadata(false));

    public static readonly DependencyProperty IconFilledProperty =
        DependencyProperty.Register(nameof(IconFilled), typeof(bool), typeof(IconButton), new PropertyMetadata(false));

    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public bool IsPrimary { get => (bool)GetValue(IsPrimaryProperty); set => SetValue(IsPrimaryProperty, value); }

    public bool IconFilled { get => (bool)GetValue(IconFilledProperty); set => SetValue(IconFilledProperty, value); }
}

/// <summary>A label on the left, a value (any content) on the right, a divider below (<c>.kv</c>).</summary>
public sealed class KeyValueRow : ContentControl
{
    static KeyValueRow() => DefaultStyleKeyProperty.OverrideMetadata(typeof(KeyValueRow), new FrameworkPropertyMetadata(typeof(KeyValueRow)));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(KeyValueRow), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsLastProperty =
        DependencyProperty.Register(nameof(IsLast), typeof(bool), typeof(KeyValueRow), new PropertyMetadata(false));

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    /// <summary>The last row of a panel has no divider.</summary>
    public bool IsLast { get => (bool)GetValue(IsLastProperty); set => SetValue(IsLastProperty, value); }
}

/// <summary>A setting: title and description on the left, its control on the right (<c>.setting</c>).</summary>
public sealed class SettingRow : ContentControl
{
    static SettingRow() => DefaultStyleKeyProperty.OverrideMetadata(typeof(SettingRow), new FrameworkPropertyMetadata(typeof(SettingRow)));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SettingRow), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsLastProperty =
        DependencyProperty.Register(nameof(IsLast), typeof(bool), typeof(SettingRow), new PropertyMetadata(false));

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    public bool IsLast { get => (bool)GetValue(IsLastProperty); set => SetValue(IsLastProperty, value); }
}

/// <summary>A titled panel (<c>.panel</c> with <c>.panel-head</c>); <see cref="HeaderContent"/> sits on the right of the title.</summary>
public sealed class DesignPanel : ContentControl
{
    static DesignPanel() => DefaultStyleKeyProperty.OverrideMetadata(typeof(DesignPanel), new FrameworkPropertyMetadata(typeof(DesignPanel)));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(DesignPanel), new PropertyMetadata(null));

    public static readonly DependencyProperty HeaderContentProperty =
        DependencyProperty.Register(nameof(HeaderContent), typeof(object), typeof(DesignPanel), new PropertyMetadata(null));

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public object? HeaderContent { get => GetValue(HeaderContentProperty); set => SetValue(HeaderContentProperty, value); }
}

/// <summary>An empty state: icon, title, description and an optional action (<c>.empty</c>).</summary>
public sealed class EmptyState : ContentControl
{
    static EmptyState() => DefaultStyleKeyProperty.OverrideMetadata(typeof(EmptyState), new FrameworkPropertyMetadata(typeof(EmptyState)));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(EmptyState), new PropertyMetadata(null));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(EmptyState), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(EmptyState), new PropertyMetadata(string.Empty));

    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
}

/// <summary>A page heading: optional eyebrow, title, description, and content on the right (a chip).</summary>
public sealed class PageHeader : ContentControl
{
    static PageHeader() => DefaultStyleKeyProperty.OverrideMetadata(typeof(PageHeader), new FrameworkPropertyMetadata(typeof(PageHeader)));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(PageHeader), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(PageHeader), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty EyebrowProperty =
        DependencyProperty.Register(nameof(Eyebrow), typeof(string), typeof(PageHeader), new PropertyMetadata(null));

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    public string? Eyebrow { get => (string?)GetValue(EyebrowProperty); set => SetValue(EyebrowProperty, value); }
}
