using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace MiWidgets;

/// <summary>A sticky note: free text saved as you type. Resizable; several can be on the desktop.</summary>
sealed class NotesWidget : Widget
{
    public static readonly WidgetKind Kind = new("notes", "Nota", "Una nota adhesiva que se guarda sola. Puedes tener varias.", "\uE70B", 260, () => new NotesWidget())
    {
        Resizable = true, Height = 220, MinWidth = 180, MinHeight = 110,
    };

    readonly DispatcherTimer _save = new() { Interval = TimeSpan.FromMilliseconds(700) };
    TextBox? _box;

    public NotesWidget()
    {
        _save.Tick += (_, _) => Flush();
    }

    string Title => Get("title", "NOTA");

    public override UIElement Build()
    {
        var (header, _, _) = Header(Title);
        header.Margin = new Thickness(0, 0, 0, 6);
        DockPanel.SetDock(header, Dock.Top);

        _box = new TextBox
        {
            Style = (Style)Application.Current.FindResource("PlainTextBox"),
            Text = Get("text", ""), AcceptsReturn = true, AcceptsTab = true, TextWrapping = TextWrapping.Wrap,
            FontSize = 14, FontFamily = F("TextFont"),
        };
        var placeholder = T(14, "NightMuted");
        placeholder.Text = "Escribe aquí…";
        placeholder.IsHitTestVisible = false;
        placeholder.Margin = new Thickness(2, 0, 0, 0);
        void Placeholder() => placeholder.Visibility = _box.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Placeholder();
        _box.TextChanged += (_, _) => { Placeholder(); _save.Stop(); _save.Start(); };
        _box.LostKeyboardFocus += (_, _) => Flush();

        // the box's own menu: edit commands, then the card's menu
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem());
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            menu.Items.Add(new MenuItem { Header = "Cortar", Tag = "\uE8C6", Command = ApplicationCommands.Cut, CommandTarget = _box });
            menu.Items.Add(new MenuItem { Header = "Copiar", Tag = "\uE8C8", Command = ApplicationCommands.Copy, CommandTarget = _box });
            menu.Items.Add(new MenuItem { Header = "Pegar", Tag = "\uE77F", Command = ApplicationCommands.Paste, CommandTarget = _box });
            menu.Items.Add(new Separator());
            Host?.FillMenu(menu, clear: false);
        };
        _box.ContextMenu = menu;

        return new DockPanel { Children = { header, new Grid { Children = { _box, placeholder } } } };
    }

    void Flush()
    {
        _save.Stop();
        if (_box == null || _box.Text == Get("text", "")) return;
        Set("text", _box.Text);
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item("Cambiar título…", "\uE8AC", () =>
        {
            var t = PromptWindow.Ask(Host!, "Título de la nota", "Título", Title);
            if (t == null) return;
            Flush();
            Set("title", string.IsNullOrWhiteSpace(t) ? "NOTA" : t.Trim().ToUpperInvariant());
            Rebuild();
        }));
        menu.Items.Add(Menus.Item("Borrar el texto", "\uE74D", () =>
        {
            if (!Ui.Confirm(null, "¿Borrar todo el texto de la nota?", "Borrar nota", "Borrar")) return;
            Set("text", "");
            Rebuild();
        }));
    }

    public override void Dispose() => Flush();
}
