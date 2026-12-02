using System.Windows;
using WpfBrush = System.Windows.Media.Brush;
using WpfButton = System.Windows.Controls.Button;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;
using WpfOrientation = System.Windows.Controls.Orientation;
using WpfStackPanel = System.Windows.Controls.StackPanel;
using WpfTextBlock = System.Windows.Controls.TextBlock;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace AnotherSurface.App;

internal sealed class QuickSlotGroupDialog : Window
{
    private readonly WpfTextBox _nameTextBox = new();

    public QuickSlotGroupDialog()
    {
        Title = "새 퀵슬롯 그룹";
        Width = 390;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        FontFamily = AnotherSurface.Windows.AppTypography.Family;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (WpfBrush)FindResource("WindowBrush");
        Foreground = (WpfBrush)FindResource("TextBrush");

        var panel = new WpfStackPanel
        {
            Margin = new Thickness(24)
        };
        panel.Children.Add(new WpfTextBlock
        {
            Text = "그룹 이름",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold
        });
        _nameTextBox.Margin = new Thickness(0, 8, 0, 0);
        _nameTextBox.Height = 32;
        _nameTextBox.MaxLength = 32;
        _nameTextBox.Padding = new Thickness(8, 4, 8, 4);
        panel.Children.Add(_nameTextBox);

        var buttons = new WpfStackPanel
        {
            Orientation = WpfOrientation.Horizontal,
            HorizontalAlignment = WpfHorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0)
        };
        var cancelButton = new WpfButton
        {
            Content = "취소",
            IsCancel = true,
            MinWidth = 78,
            Margin = new Thickness(0, 0, 8, 0)
        };
        var createButton = new WpfButton
        {
            Content = "만들기",
            IsDefault = true,
            MinWidth = 78,
            Foreground = (WpfBrush)FindResource("AccentTextBrush"),
            Background = (WpfBrush)FindResource("AccentBrush")
        };
        createButton.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_nameTextBox.Text))
            {
                return;
            }

            DialogResult = true;
        };
        buttons.Children.Add(cancelButton);
        buttons.Children.Add(createButton);
        panel.Children.Add(buttons);
        Content = panel;
        Loaded += (_, _) => _nameTextBox.Focus();
    }

    public string GroupName => _nameTextBox.Text;
}
