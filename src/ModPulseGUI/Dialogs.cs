using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ModPulse.Gui;

/// <summary>Base for the small themed dialogs: title, a message and a row of buttons.</summary>
public abstract class DialogWindow : Window
{
    protected DialogWindow(string title)
    {
        Title = title;
        Width = 480;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        this[!BackgroundProperty] = this.GetResourceObservable("Brush.Window").ToBinding();
        this[!ForegroundProperty] = this.GetResourceObservable("Brush.Text").ToBinding();
    }

    protected static TextBlock Message(string text)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        block.Classes.Add("muted");
        return block;
    }

    protected static StackPanel Buttons(params Button[] buttons)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 16, 0, 0),
        };
        foreach (var button in buttons)
        {
            button.MinWidth = 90;
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            panel.Children.Add(button);
        }

        return panel;
    }

    /// <summary>Shows the dialog over <paramref name="owner"/> (or on its own when there is none).</summary>
    protected async Task<T?> ShowOverAsync<T>(Window? owner)
    {
        if (owner is not null)
        {
            return await ShowDialog<T?>(owner);
        }

        var done = new TaskCompletionSource<T?>();
        Closed += (_, _) => done.TrySetResult(_result is T t ? t : default);
        Show();
        return await done.Task;
    }

    private object? _result;

    /// <summary>Closes with a result (works for both dialog and standalone use).</summary>
    protected void CloseWith(object? result)
    {
        _result = result;
        Close(result);
    }
}

/// <summary>A message with OK, or a question with Yes/No.</summary>
public sealed class MessageDialog : DialogWindow
{
    private MessageDialog(string title, string message, string okText, string? cancelText)
        : base(title)
    {
        var ok = new Button { Content = okText, IsDefault = true };
        ok.Classes.Add("primary");
        ok.Click += (_, _) => CloseWith(true);

        var buttons = new List<Button>();
        if (cancelText is not null)
        {
            var cancel = new Button { Content = cancelText, IsCancel = true };
            cancel.Click += (_, _) => CloseWith(false);
            buttons.Add(cancel);
        }

        buttons.Add(ok);
        Content = new StackPanel
        {
            Margin = new Thickness(20, 18, 20, 18),
            Children = { Message(message), Buttons([.. buttons]) },
        };
    }

    /// <summary>True for OK/Yes, false for No, null when closed another way.</summary>
    public static Task<bool?> ShowAsync(Window? owner, string title, string message, string okText, string? cancelText)
    {
        return new MessageDialog(title, message, okText, cancelText).ShowOverAsync<bool?>(owner);
    }
}

/// <summary>Asks for one line of text, or a secret (masked).</summary>
public sealed class InputDialog : DialogWindow
{
    private readonly TextBox _input;

    internal InputDialog(string title, string message, string? initial, bool isSecret, string okText)
        : base(title)
    {
        _input = new TextBox { Text = initial ?? string.Empty };
        if (isSecret)
        {
            _input.PasswordChar = '•';
        }

        _input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                CloseWith(_input.Text ?? string.Empty);
            }
        };

        var cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (_, _) => CloseWith(null);
        var ok = new Button { Content = okText, IsDefault = true };
        ok.Classes.Add("primary");
        ok.Click += (_, _) => CloseWith(_input.Text ?? string.Empty);

        Content = new StackPanel
        {
            Margin = new Thickness(20, 18, 20, 18),
            Children = { Message(message), _input, Buttons(cancel, ok) },
        };

        Opened += (_, _) =>
        {
            _input.Focus();
            _input.SelectAll();
        };
    }

    /// <summary>The entered text, or null when cancelled.</summary>
    public static Task<string?> AskAsync(
        Window? owner,
        string title,
        string message,
        string? initial,
        bool isSecret = false,
        string okText = "OK"
    )
    {
        return new InputDialog(title, message, initial, isSecret, okText).ShowOverAsync<string?>(owner);
    }
}
