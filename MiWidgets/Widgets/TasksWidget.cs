using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MiWidgets.Tasks;

namespace MiWidgets;

/// <summary>
/// A to-do list. Type and press Enter to add ("#acme …" files it under ACME); tick to finish; click a
/// task to see its note, double-click to edit, drag to reorder or move to another group. Every
/// "Tareas" widget shows the same list (tareas.json), all of it or a single group.
/// </summary>
sealed class TasksWidget : Widget
{
    public static readonly WidgetKind Kind = new("tasks", L.T("Tareas"),
        L.T("Lista de pendientes con grupos por #cliente y colores."), "\uE9D5", 290, () => new TasksWidget())
    {
        Resizable = true, Height = 380, MinWidth = 220, MinHeight = 170,
    };

    const string DragFormat = "MiWidgets.Task";
    /// <summary>Parsing typed dates (d/M/yyyy in every language).</summary>
    static readonly CultureInfo Es = new("es-ES");

    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMinutes(30) };
    readonly HashSet<string> _open = new();
    bool _subscribed;
    StackPanel? _list;
    ScrollViewer? _scroll;
    TextBlock? _count;
    TextBox? _input;
    Point _press;
    TaskItem? _pressed;

    public TasksWidget()
    {
        _clock.Tick += (_, _) => Fill();
    }

    /// <summary>"" = every group; otherwise only that group, and new tasks go there.</summary>
    string Filter => TaskStore.Canonical(Get("group", "")) ?? "";
    bool ShowDone => Get("showDone", false);

    HashSet<string> Collapsed
    {
        get => new(Get("collapsed", "").Split('\u001F', StringSplitOptions.RemoveEmptyEntries), StringComparer.CurrentCultureIgnoreCase);
        set => Set("collapsed", string.Join('\u001F', value));
    }

    void OnChanged() => Fill();

    public override UIElement Build()
    {
        if (!_subscribed)
        {
            _subscribed = true;
            TaskStore.Changed += OnChanged;
            _clock.Start();
        }

        var (header, _, chip) = Header(Filter == "" ? L.T("TAREAS") : Filter.ToUpper(L.Culture), "0");
        _count = chip;
        header.Margin = new Thickness(0, 0, 0, 8);
        DockPanel.SetDock(header, Dock.Top);

        // new task
        string typed = _input?.Text ?? "";
        _input = new TextBox
        {
            Style = (Style)Application.Current.FindResource("PlainTextBox"), Text = typed, FontSize = 13.5, FontFamily = F("TextFont"),
            AcceptsReturn = false, VerticalAlignment = VerticalAlignment.Center,
        };
        var placeholder = T(13.5, "NightMuted");
        placeholder.Text = Filter == "" ? L.T("Nueva tarea…   #grupo") : L.T("Nueva tarea…");
        placeholder.IsHitTestVisible = false;
        placeholder.Margin = new Thickness(2, 0, 0, 0);
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        void Placeholder() => placeholder.Visibility = _input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Placeholder();
        _input.TextChanged += (_, _) => Placeholder();
        _input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { AddTyped(); e.Handled = true; }
            else if (e.Key == Key.Escape) { _input.Clear(); e.Handled = true; }
        };
        var plus = T(12, "NightMuted");
        plus.Text = "\uE710";
        plus.FontFamily = Ui.Icons;
        plus.VerticalAlignment = VerticalAlignment.Center;
        plus.Margin = new Thickness(0, 0, 9, 0);
        plus.Cursor = Cursors.Hand;
        plus.ToolTip = L.T("Añadir");
        Clickable(plus, AddTyped);
        var inputRow = new DockPanel { Children = { plus, new Grid { Children = { _input, placeholder } } } };
        DockPanel.SetDock(plus, Dock.Left);
        var inputBox = new Border
        {
            Background = R("NightHover"), BorderBrush = R("NightHairline"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 7), Margin = new Thickness(0, 0, 0, 8),
            Child = inputRow, Cursor = Cursors.IBeam,
        };
        inputBox.MouseLeftButtonDown += (_, e) => { _input.Focus(); e.Handled = true; };
        DockPanel.SetDock(inputBox, Dock.Top);

        _list = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
        _scroll = new ScrollViewer
        {
            Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false, Margin = new Thickness(0, 0, -8, 0),
        };
        Fill();
        return new DockPanel { Children = { header, inputBox, _scroll } };
    }

    void AddTyped()
    {
        if (_input == null) return;
        var (text, group) = TaskStore.Parse(_input.Text);
        if (text == "") return;
        _input.Clear();
        TaskStore.Add(text, group ?? (Filter == "" ? null : Filter));
        _input.Focus();
    }

    // ================= list =================

    void Fill()
    {
        if (_list == null || _scroll == null) return;
        double offset = _scroll.VerticalOffset;
        _list.Children.Clear();

        var filter = Filter;
        bool Shown(TaskItem t) => filter == "" || TaskStore.SameGroup(t.Group, filter);
        var all = TaskStore.All.Where(Shown).OrderBy(t => t.Order).ToList();
        var pending = all.Where(t => t.Done == null).ToList();
        var done = all.Where(t => t.Done != null).OrderByDescending(t => t.Done).ToList();
        if (_count != null) _count.Text = pending.Count.ToString();

        if (pending.Count == 0)
        {
            var empty = T(12.5, "NightMuted");
            empty.TextWrapping = TextWrapping.Wrap;
            empty.Margin = new Thickness(2, 4, 0, 4);
            empty.Text = TaskStore.All.Count == 0
                ? L.T("No hay tareas. Escribe arriba y pulsa Enter; con #nombre van a un grupo.")
                : L.T("Nada pendiente.");
            _list.Children.Add(empty);
        }
        else if (filter != "")
        {
            foreach (var t in pending) _list.Children.Add(Row(t));
        }
        else
        {
            foreach (var t in pending.Where(t => t.Group == null)) _list.Children.Add(Row(t));
            var collapsed = Collapsed;
            foreach (var g in TaskStore.Groups())
            {
                var items = pending.Where(t => TaskStore.SameGroup(t.Group, g)).ToList();
                if (items.Count == 0) continue;
                bool shut = collapsed.Contains(g);
                _list.Children.Add(GroupHeader(g, items.Count, shut, _list.Children.Count == 0));
                if (!shut) foreach (var t in items) _list.Children.Add(Row(t));
            }
        }

        if (done.Count > 0)
            _list.Children.Add(DoneHeader(done.Count));
        if (done.Count > 0 && ShowDone)
            foreach (var t in done) _list.Children.Add(Row(t));

        _scroll.ScrollToVerticalOffset(offset);
    }

    UIElement GroupHeader(string group, int count, bool collapsed, bool first)
    {
        var arrow = T(8.5, "NightMuted");
        arrow.Text = collapsed ? "\uE76C" : "\uE70D";
        arrow.FontFamily = Ui.Icons;
        arrow.VerticalAlignment = VerticalAlignment.Center;
        arrow.Width = 14;
        var name = T(11.5, "NightGold", "TextFont", FontWeights.SemiBold);
        name.Text = group.ToUpper(L.Culture);
        if (TaskStore.ColorOf(TaskStore.GroupColor(group)) is { } gc) name.Foreground = new SolidColorBrush(gc);
        var n = T(11, "NightMuted", "SmallFont");
        n.Text = "  " + count;
        n.VerticalAlignment = VerticalAlignment.Center;
        var row = new Border
        {
            Background = Brushes.Transparent, Padding = new Thickness(0, 3, 0, 3), Margin = new Thickness(0, first ? 0 : 10, 0, 2),
            Cursor = Cursors.Hand, AllowDrop = true, BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = R("NightHairline"),
            ToolTip = collapsed ? L.T("Desplegar") : L.T("Plegar"),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { arrow, name, n } },
        };
        Clickable(row, () =>
        {
            var set = Collapsed;
            if (!set.Remove(group)) set.Add(group);
            Collapsed = set;
            Fill();
        });
        // dropping a task on a group header moves it to the end of that group
        DropTarget(row, dragged =>
        {
            var ordered = TaskStore.All.OrderBy(t => t.Order).ToList();
            var last = ordered.LastOrDefault(t => t != dragged && TaskStore.SameGroup(t.Group, group));
            var before = last == null ? null : ordered.SkipWhile(t => t != last).Skip(1).FirstOrDefault(t => t != dragged);
            TaskStore.Move(dragged, before, group);
        });
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem());
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            menu.Items.Add(ColorMenuItem(menu, TaskStore.GroupColor(group), id => TaskStore.SetGroupColor(group, id), L.T("Color del grupo")));
            menu.Items.Add(Menus.Item(collapsed ? L.T("Desplegar") : L.T("Plegar"), collapsed ? "\uE70D" : "\uE70E", () =>
            {
                var set = Collapsed;
                if (!set.Remove(group)) set.Add(group);
                Collapsed = set;
                Fill();
            }));
            menu.Items.Add(Menus.Item(L.T("Ver solo este grupo"), "\uE71C", () => { Set("group", group); Rebuild(); }));
            menu.Items.Add(new Separator());
            Host?.FillMenu(menu, clear: false);
        };
        row.ContextMenu = menu;
        return row;
    }

    /// <summary>A menu row of colour dots; picking one closes the menu.</summary>
    internal static MenuItem ColorMenuItem(ContextMenu menu, string? current, Action<string?> pick, string tip)
    {
        var item = new MenuItem { Tag = "\uE790", StaysOpenOnClick = true, ToolTip = tip };
        item.Header = Swatches(current, id => { menu.IsOpen = false; pick(id); }, "NightText", 15);
        return item;
    }

    /// <summary>"No colour" and the palette as round dots; the chosen one has a ring.</summary>
    internal static StackPanel Swatches(string? current, Action<string?> pick, string ringKey, double size)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var all = new List<(string? Id, string Name, Color? Color)> { (null, L.T("Sin color"), null) };
        all.AddRange(TaskStore.Palette.Select(p => ((string?)p.Id, p.Name, (Color?)p.Color)));
        foreach (var (id, name, color) in all)
        {
            bool on = id == current;
            var dot = new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(size / 2),
                Background = color is { } c ? new SolidColorBrush(c) : Brushes.Transparent,
                BorderBrush = color == null ? (Brush)Application.Current.FindResource("NightMuted") : Brushes.Transparent,
                BorderThickness = new Thickness(color == null ? 1.5 : 0),
            };
            if (color == null)
                dot.Child = new TextBlock
                {
                    Text = "\uE711", FontFamily = Ui.Icons, FontSize = size * 0.5, HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)Application.Current.FindResource("NightMuted"),
                };
            var ring = new Border
            {
                Padding = new Thickness(2), CornerRadius = new CornerRadius(size / 2 + 3), BorderThickness = new Thickness(1.5),
                BorderBrush = on ? (Brush)Application.Current.FindResource(ringKey) : Brushes.Transparent,
                Margin = new Thickness(0, 0, 3, 0), Child = dot, Cursor = Cursors.Hand, ToolTip = name, Background = Brushes.Transparent,
            };
            ring.MouseLeftButtonDown += (_, e) => e.Handled = true;
            ring.MouseLeftButtonUp += (_, e) => { e.Handled = true; pick(id); };
            row.Children.Add(ring);
        }
        return row;
    }

    UIElement DoneHeader(int count)
    {
        var arrow = T(8.5, "NightMuted");
        arrow.Text = ShowDone ? "\uE70D" : "\uE76C";
        arrow.FontFamily = Ui.Icons;
        arrow.VerticalAlignment = VerticalAlignment.Center;
        arrow.Width = 14;
        var name = T(11.5, "NightMuted", "TextFont", FontWeights.SemiBold);
        name.Text = L.F("HECHAS  {0}", count);
        var row = new Border
        {
            Background = Brushes.Transparent, Padding = new Thickness(0, 3, 0, 3), Margin = new Thickness(0, 12, 0, 2), Cursor = Cursors.Hand,
            ToolTip = L.F("Se borran solas a los {0} días", TaskStore.KeepDoneDays),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { arrow, name } },
        };
        Clickable(row, () => { Set("showDone", !ShowDone); Fill(); });
        return row;
    }

    UIElement Row(TaskItem t)
    {
        bool done = t.Done != null;
        var color = TaskStore.Effective(t);
        Brush? accent = color is { } ac ? new SolidColorBrush(ac) : null;

        // tick
        var tick = new Border
        {
            Width = 16, Height = 16, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1.5),
            BorderBrush = accent ?? R(done ? "NightGold" : "NightMuted"), Background = done ? accent ?? R("NightGold") : Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 10, 0), Cursor = Cursors.Hand,
            ToolTip = done ? L.T("Marcar como pendiente") : L.T("Marcar como hecha"),
        };
        var check = T(9, "NightInk");
        check.Text = "\uE73E";
        check.FontFamily = Ui.Icons;
        check.HorizontalAlignment = HorizontalAlignment.Center;
        check.VerticalAlignment = VerticalAlignment.Center;
        check.Visibility = done ? Visibility.Visible : Visibility.Hidden;
        tick.Child = check;
        if (accent != null && !done) tick.BorderThickness = new Thickness(2);
        tick.MouseEnter += (_, _) => { if (!done) { check.Visibility = Visibility.Visible; check.Foreground = accent ?? R("NightMuted"); } };
        tick.MouseLeave += (_, _) => { if (!done) check.Visibility = Visibility.Hidden; };
        Clickable(tick, () => TaskStore.SetDone(t, !done));

        // text, details, note
        var text = T(13.5, done ? "NightMuted" : "NightText");
        text.Text = t.Text;
        text.TextWrapping = TextWrapping.Wrap;
        text.TextTrimming = TextTrimming.None;
        if (done) text.TextDecorations = TextDecorations.Strikethrough;
        var body = new StackPanel { Children = { text } };

        var meta = new WrapPanel { Margin = new Thickness(0, 1, 0, 0) };
        void Meta(string s, string brush, string? glyph = null, bool bold = false)
        {
            if (meta.Children.Count > 0) meta.Children.Add(Small("  ·  ", "NightFaint"));
            if (glyph != null)
            {
                var g = Small(glyph, brush);
                g.FontFamily = Ui.Icons;
                g.FontSize = 9.5;
                g.Margin = new Thickness(0, 1, 4, 0);
                meta.Children.Add(g);
            }
            var tb = Small(s, brush);
            if (bold) tb.FontWeight = FontWeights.SemiBold;
            meta.Children.Add(tb);
        }
        if (done) Meta(L.F("hecha {0}", Ago(t.Done!.Value)), "NightFaint");
        else
        {
            if (t.Due is { } due)
            {
                var (s, brush) = DueText(due);
                Meta(s, brush, "\uE787", brush != "NightMuted");
            }
            int days = (DateTime.Today - t.Created.Date).Days;
            Meta(Ago(t.Created), days >= 30 ? "NightRed" : "NightMuted");
        }
        if (t.Note != "") Meta(_open.Contains(t.Id) ? L.T("nota") : L.T("nota…"), "NightMuted", "\uE70B");
        if (Filter == "" && done && t.Group != null) Meta("#" + t.Group, "NightFaint");
        body.Children.Add(meta);

        if (t.Note != "" && _open.Contains(t.Id))
        {
            var note = T(12, "NightSecondary");
            note.Text = t.Note;
            note.TextWrapping = TextWrapping.Wrap;
            note.TextTrimming = TextTrimming.None;
            note.Margin = new Thickness(0, 5, 0, 2);
            body.Children.Add(new Border
            {
                BorderBrush = R("NightHairline"), BorderThickness = new Thickness(2, 0, 0, 0), Padding = new Thickness(8, 0, 0, 0),
                Margin = new Thickness(0, 4, 0, 2), Child = note,
            });
        }

        var grid = new DockPanel { Children = { tick, body } };
        DockPanel.SetDock(tick, Dock.Left);
        // a coloured task: its colour on the circle and a faint wash behind
        Brush rest = Brushes.Transparent;
        if (color is { } wc && !done)
        {
            rest = new SolidColorBrush(Color.FromArgb(0x1E, wc.R, wc.G, wc.B));
        }
        var row = new Border
        {
            Child = grid, Background = rest, CornerRadius = new CornerRadius(6), Padding = new Thickness(5, 5, 5, 5), ClipToBounds = false,
            Margin = new Thickness(-5, 0, -5, 1), BorderThickness = new Thickness(0, 2, 0, 0), BorderBrush = Brushes.Transparent,
            AllowDrop = !done, ToolTip = null,
        };
        row.MouseEnter += (_, _) => row.Background = R("NightHover");
        row.MouseLeave += (_, _) => row.Background = rest;

        // click: note; double click: edit; drag: move (the card itself does not move)
        row.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (e.ClickCount == 2) { _pressed = null; Edit(t); return; }
            _press = e.GetPosition(row);
            _pressed = t;
        };
        row.MouseMove += (_, e) =>
        {
            if (_pressed != t || e.LeftButton != MouseButtonState.Pressed || done) return;
            var p = e.GetPosition(row);
            if (Math.Abs(p.X - _press.X) < 5 && Math.Abs(p.Y - _press.Y) < 5) return;
            _pressed = null;
            row.Opacity = 0.5;
            try { DragDrop.DoDragDrop(row, new DataObject(DragFormat, t.Id), DragDropEffects.Move); }
            finally { row.Opacity = 1; }
        };
        row.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (_pressed != t) return;
            _pressed = null;
            if (t.Note == "") return;
            if (!_open.Remove(t.Id)) _open.Add(t.Id);
            Fill();
        };
        if (!done) DropTarget(row, dragged => TaskStore.Move(dragged, t, t.Group));

        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem());
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            menu.Items.Add(ColorMenuItem(menu, t.Color, id => TaskStore.SetColor(t, id), L.T("Color de la tarea")));
            menu.Items.Add(Menus.Item(L.T("Editar…"), "\uE70F", () => Edit(t)));
            menu.Items.Add(Menus.Item(done ? L.T("Marcar como pendiente") : L.T("Marcar como hecha"), done ? "\uE7A7" : "\uE73E", () => TaskStore.SetDone(t, !done)));
            menu.Items.Add(Menus.Item(L.T("Borrar la tarea"), "\uE74D", () => TaskStore.Delete(t)));
            menu.Items.Add(new Separator());
            Host?.FillMenu(menu, clear: false);
        };
        row.ContextMenu = menu;
        return row;
    }

    TextBlock Small(string s, string brush)
    {
        var tb = T(11, brush, "SmallFont");
        tb.Text = s;
        return tb;
    }

    /// <summary>Accepts a dragged task: a gold line on top while over it, <paramref name="drop"/> on release.</summary>
    static void DropTarget(Border target, Action<TaskItem> drop)
    {
        var normal = target.BorderBrush;
        var thickness = target.BorderThickness;
        TaskItem? Dragged(DragEventArgs e) => e.Data.GetData(DragFormat) is string id ? TaskStore.All.FirstOrDefault(t => t.Id == id) : null;
        target.DragEnter += (_, e) =>
        {
            if (Dragged(e) == null) return;
            target.BorderBrush = R("NightGold");
            target.BorderThickness = new Thickness(0, 2, 0, thickness.Bottom);
        };
        target.DragLeave += (_, _) => { target.BorderBrush = normal; target.BorderThickness = thickness; };
        target.DragOver += (_, e) => { e.Effects = Dragged(e) != null ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
        target.Drop += (_, e) =>
        {
            target.BorderBrush = normal;
            target.BorderThickness = thickness;
            if (Dragged(e) is { } t) drop(t);
            e.Handled = true;
        };
    }

    // ================= texts =================

    static string Ago(DateTime when)
    {
        int days = (DateTime.Today - when.Date).Days;
        return days switch
        {
            <= 0 => L.T("hoy"),
            1 => L.T("ayer"),
            < 7 => L.F("hace {0} días", days),
            < 14 => L.T("hace 1 sem"),
            < 30 => L.F("hace {0} sem", days / 7),
            < 60 => L.T("hace 1 mes"),
            < 365 => L.F("hace {0} meses", days / 30),
            < 730 => L.T("hace más de un año"),
            _ => L.F("hace {0} años", days / 365),
        };
    }

    static (string Text, string Brush) DueText(DateTime due)
    {
        int days = (due.Date - DateTime.Today).Days;
        return days switch
        {
            < 0 => (L.F("venció el {0}", due.ToString(L.T("d MMM"), L.Culture).TrimEnd('.')), "NightRed"),
            0 => (L.T("hoy"), "NightGold"),
            1 => (L.T("mañana"), "NightGold"),
            < 7 => (due.ToString("dddd", L.Culture), "NightSecondary"),
            _ => (due.ToString(due.Year == DateTime.Today.Year ? L.T("d MMM") : L.T("d MMM yyyy"), L.Culture).TrimEnd('.'), "NightMuted"),
        };
    }

    // ================= dialogs =================

    void Edit(TaskItem t)
    {
        var (w, apply) = EditDialog(t);
        if (w.ShowDialog() == true) apply();
    }

    /// <summary>The edit dialog, not shown yet (the preview renders it), and what "Guardar" does.</summary>
    internal (Window Window, Action Apply) EditDialog(TaskItem t)
    {
        var w = Ui.Dialog(Host, L.T("Editar tarea"), 440);
        var text = new TextBox { Text = t.Text };
        var group = new TextBox { Text = t.Group ?? "" };
        var groups = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        foreach (var g in TaskStore.Groups())
        {
            var b = new Button { Content = "#" + g, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(9, 2, 9, 3), FontSize = 12 };
            b.Click += (_, _) => group.Text = g;
            groups.Children.Add(b);
        }
        var due = new TextBox { Text = t.Due?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "", Width = 112, Margin = new Thickness(0, 0, 0, 6) };
        var dueRow = new WrapPanel { Children = { due } };
        foreach (var (label, value) in new (string, Func<string>)[]
                 {
                     (L.T("Hoy"), () => DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
                     (L.T("Mañana"), () => DateTime.Today.AddDays(1).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
                     (L.T("+1 semana"), () => DateTime.Today.AddDays(7).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
                     (L.T("Quitar"), () => ""),
                 })
        {
            var b = new Button { Content = label, Margin = new Thickness(6, 0, 0, 6), Padding = new Thickness(9, 2, 9, 3), FontSize = 12 };
            b.Click += (_, _) => due.Text = value();
            dueRow.Children.Add(b);
        }
        var note = new TextBox
        {
            Text = t.Note, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 110,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top,
        };
        string? colorId = t.Color;
        var colorHost = new Border();
        void Paint() => colorHost.Child = Swatches(colorId, id => { colorId = id; Paint(); }, "Fg", 18);
        Paint();
        DateTime? parsed = t.Due;
        bool Valid()
        {
            if (string.IsNullOrWhiteSpace(text.Text)) { Ui.Warn(w, L.T("La tarea no puede quedar vacía.")); return false; }
            if (due.Text.Trim() == "") { parsed = null; return true; }
            if (ParseDate(due.Text.Trim()) is { } d) { parsed = d; return true; }
            Ui.Warn(w, L.T("No entiendo la fecha. Escríbela como 24/12 o 24/12/2026."));
            return false;
        }
        Ui.Chrome(w, new StackPanel
        {
            Margin = new Thickness(20, 16, 20, 18),
            Children =
            {
                Ui.Label(L.T("Tarea")), text,
                Ui.Label(L.T("Grupo (vacío: sin grupo)"), 12), group, groups,
                Ui.Label(L.T("Fecha límite"), 6), dueRow,
                Ui.Label(t.Group != null && TaskStore.GroupColor(t.Group) != null ? L.T("Color (sin color: el del grupo)") : L.T("Color"), 6), colorHost,
                Ui.Label(L.T("Nota"), 12), note,
                Ui.Buttons(w, L.T("Guardar"), Valid),
            },
        });
        w.Loaded += (_, _) => { text.Focus(); text.CaretIndex = text.Text.Length; };
        return (w, () =>
        {
            var (clean, tag) = TaskStore.Parse(text.Text);
            t.Text = clean == "" ? text.Text.Trim() : clean;
            t.Group = TaskStore.Canonical(tag ?? group.Text);
            t.Due = parsed;
            t.Color = colorId;
            t.Note = note.Text.Trim();
            TaskStore.Commit();
        });
    }

    static DateTime? ParseDate(string s)
    {
        string[] full = ["d/M/yyyy", "d/M/yy", "d-M-yyyy", "d-M-yy", "d.M.yyyy"];
        if (DateTime.TryParseExact(s, full, Es, DateTimeStyles.None, out var d)) return d.Date;
        if (DateTime.TryParseExact(s, ["d/M", "d-M", "d.M"], Es, DateTimeStyles.None, out d))
        {
            var guess = new DateTime(DateTime.Today.Year, d.Month, d.Day);
            // "3/1" written in December means next January
            return guess < DateTime.Today.AddMonths(-2) ? guess.AddYears(1) : guess;
        }
        return null;
    }

    static TextBlock Wrapped(TextBlock t) { t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 0, 0, 10); return t; }

    void PickGroup()
    {
        var groups = TaskStore.Groups();
        if (groups.Count == 0)
        {
            Ui.Alert(Host, L.T("Todavía no hay grupos. Escribe #nombre al añadir una tarea para crear uno."), L.T("Ver un grupo"));
            return;
        }
        var w = Ui.Dialog(Host, L.T("Ver un solo grupo"), 360);
        string? chosen = null;
        var list = new WrapPanel();
        foreach (var g in groups)
        {
            var b = new Button { Content = "#" + g, Margin = new Thickness(0, 0, 8, 8), MinWidth = 70 };
            b.Click += (_, _) => { chosen = g; w.DialogResult = true; };
            list.Children.Add(b);
        }
        Ui.Chrome(w, new StackPanel
        {
            Margin = new Thickness(20, 16, 20, 18),
            Children =
            {
                Wrapped(Ui.Label(L.T("Este widget mostrará solo ese grupo, y lo que añadas irá a él."))), list,
                new Button { Content = L.T("Cancelar"), IsCancel = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) },
            },
        });
        if (w.ShowDialog() != true || chosen == null) return;
        Set("group", chosen);
        Rebuild();
    }

    // ================= menu =================

    public override void FillMenu(ContextMenu menu)
    {
        if (Filter == "") menu.Items.Add(Menus.Item(L.T("Ver un solo grupo…"), "\uE71C", PickGroup));
        else menu.Items.Add(Menus.Item(L.T("Ver todos los grupos"), "\uE71C", () => { Set("group", ""); Rebuild(); }));
        menu.Items.Add(Menus.Check(L.T("Mostrar las hechas"), ShowDone, () => { Set("showDone", !ShowDone); Fill(); }));
        if (TaskStore.All.Any(t => t.Done != null))
            menu.Items.Add(Menus.Item(L.T("Borrar las hechas"), "\uE74D", () =>
            {
                if (Ui.Confirm(null, L.T("¿Borrar ya todas las tareas hechas? (Se borran solas a los 30 días.)"), L.T("Borrar las hechas"), L.T("Borrar")))
                    TaskStore.ClearDone();
            }));
    }

    public override void Dispose()
    {
        _clock.Stop();
        TaskStore.Changed -= OnChanged;
    }
}
