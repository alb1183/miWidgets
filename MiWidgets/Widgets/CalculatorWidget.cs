using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MiWidgets.Calc;

namespace MiWidgets;

/// <summary>
/// A calculator: type the whole operation on one line ("1.250*3", "5 GB en MB", "hoy + 45 días");
/// the result shows as you type, Enter keeps it in the history and in "ans". Optional keypad.
/// </summary>
sealed class CalculatorWidget : Widget
{
    public static readonly WidgetKind Kind = new("calculator", L.T("Calculadora"),
        L.T("Escribe la operación entera. También convierte unidades, monedas y fechas."), "\uE8EF", 280, () => new CalculatorWidget());

    const int Keep = 30, Shown = 4;
    readonly DispatcherTimer _copied = new() { Interval = TimeSpan.FromSeconds(1.4) };
    TextBox? _input;
    TextBlock? _result, _hint;
    StackPanel? _history;
    CalcResult? _current;
    int _browse = -1;
    bool _subscribed;

    public CalculatorWidget()
    {
        _copied.Tick += (_, _) => { _copied.Stop(); Evaluate(); };
    }

    bool Keypad => Get("keypad", true);

    /// <summary>Newest first: (line, result text, copy text, number or null).</summary>
    List<(string Line, string Text, string Copy, double? Number)> History
    {
        get
        {
            var list = new List<(string, string, string, double?)>();
            if (State.Settings["history"] is JsonArray a)
                foreach (var n in a)
                    if (n is JsonObject o && o["line"]?.GetValue<string>() is { } line)
                        list.Add((line, o["text"]?.GetValue<string>() ?? "", o["copy"]?.GetValue<string>() ?? "", Number(o["n"])));
            return list;
        }
        set
        {
            var a = new JsonArray();
            foreach (var (line, text, copy, n) in value.Take(Keep))
            {
                var o = new JsonObject { ["line"] = line, ["text"] = text, ["copy"] = copy };
                if (n is { } x) o["n"] = x;
                a.Add(o);
            }
            State.Settings["history"] = a;
            Save();
        }
    }

    static double? Number(JsonNode? node) => node is JsonValue v
        ? v.TryGetValue<double>(out var d) ? d : v.TryGetValue<long>(out var l) ? l : v.TryGetValue<int>(out var i) ? i : null
        : null;

    double? Ans => History.FirstOrDefault(h => h.Number != null).Number;

    void OnRates() => Evaluate();

    /// <summary>Preview: a line already typed.</summary>
    internal void Type(string line) { if (_input != null) _input.Text = line; }

    public override UIElement Build()
    {
        if (!_subscribed)
        {
            _subscribed = true;
            Rates.Changed += OnRates;
        }

        var (header, _, _) = Header(L.T("CALCULADORA"));
        header.Margin = new Thickness(0, 0, 0, 8);

        // the line
        string typed = _input?.Text ?? "";
        _input = new TextBox
        {
            Style = (Style)Application.Current.FindResource("PlainTextBox"), Text = typed, FontSize = 15, FontFamily = F("TextFont"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        var placeholder = T(14, "NightMuted");
        placeholder.Text = L.T("Escribe una operación…");
        placeholder.IsHitTestVisible = false;
        placeholder.Margin = new Thickness(2, 0, 0, 0);
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        void Placeholder() => placeholder.Visibility = _input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Placeholder();
        _input.TextChanged += (_, _) => { Placeholder(); _browse = -1; Evaluate(); };
        _input.PreviewKeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Enter: Commit(); e.Handled = true; break;
                case Key.Escape: _input.Clear(); e.Handled = true; break;
                case Key.Up: Browse(+1); e.Handled = true; break;
                case Key.Down: Browse(-1); e.Handled = true; break;
            }
        };
        var inputBox = new Border
        {
            Background = R("NightHover"), BorderBrush = R("NightHairline"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 7, 10, 8), Cursor = Cursors.IBeam,
            Child = new Grid { Children = { _input, placeholder } },
        };
        inputBox.MouseLeftButtonDown += (_, e) => { _input.Focus(); e.Handled = true; };

        // the result: big, right-aligned; click copies it
        _result = Bright(T(26, "NightBright", "DisplayLight"));
        _result.TextAlignment = TextAlignment.Right;
        _result.HorizontalAlignment = HorizontalAlignment.Right;
        _result.Cursor = Cursors.Hand;
        _result.Margin = new Thickness(0, 6, 0, 0);
        Clickable(_result, CopyResult);
        _hint = T(11.5, "NightMuted", "SmallFont");
        _hint.TextAlignment = TextAlignment.Right;
        _hint.HorizontalAlignment = HorizontalAlignment.Right;
        _hint.TextWrapping = TextWrapping.Wrap;
        _hint.TextTrimming = TextTrimming.None;
        _hint.MinHeight = 15;

        _history = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        var panel = new StackPanel { Children = { header, inputBox, _result, _hint, _history } };
        if (Keypad) panel.Children.Add(BuildKeypad());
        FillHistory();
        Evaluate();
        return panel;
    }

    // ================= evaluating =================

    void Evaluate()
    {
        if (_input == null || _result == null || _hint == null) return;
        _current = null;
        var line = _input.Text;
        if (line.Trim() == "")
        {
            // the last result stays (it is "ans"), so Enter does not make it vanish
            var last = History.FirstOrDefault();
            if (last.Line != null) _current = new CalcResult(last.Text, last.Number, last.Copy);
            _result.Text = last.Line != null ? last.Text : "0";
            _result.FontSize = _result.Text.Length > 16 ? 18 : _result.Text.Length > 11 ? 22 : 26;
            _result.ToolTip = _current != null ? L.F("Clic para copiar {0}", _current.Copy) : null;
            _result.Opacity = last.Line != null ? 1 : 0.35;
            _hint.Text = "";
            _hint.Foreground = R("NightMuted");
            return;
        }
        try
        {
            _current = Calculator.Evaluate(line, Ans);
            _result.Text = _current.Text;
            _result.Opacity = 1;
            _result.FontSize = _current.Text.Length > 16 ? 18 : _current.Text.Length > 11 ? 22 : 26;
            _result.ToolTip = L.F("Clic para copiar {0}", _current.Copy);
            _hint.Text = HasCurrency(line) ? L.F("Cambio del BCE del {0}", DayText(Rates.Day)) : "";
            _hint.Foreground = R("NightMuted");
        }
        catch (NeedRates e)
        {
            Rates.Ensure();
            _result.Opacity = 0.35;
            _hint.Text = Rates.Failed ? L.T("No se ha podido cargar el cambio de moneda (¿sin conexión?)") : e.Message;
            _hint.Foreground = R("NightMuted");
        }
        catch (CalcError e)
        {
            // while typing the last result stays, dimmed; the reason goes below
            _result.Opacity = 0.35;
            _hint.Text = e.Message;
            _hint.Foreground = R("NightMuted");
        }
    }

    static string DayText(string iso) =>
        DateTime.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)
            ? d.ToString(L.T("d 'de' MMMM"), L.Culture) : iso;

    static bool HasCurrency(string line) =>
        line.IndexOfAny(['€', '$', '£', '¥']) >= 0 ||
        Calculator.Currencies.Any(c => System.Text.RegularExpressions.Regex.IsMatch(line, $@"\b{c}\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

    void Commit()
    {
        if (_input == null || _input.Text.Trim() == "") return;
        Evaluate();
        if (_current == null) return;
        var h = History;
        h.Insert(0, (_input.Text.Trim(), _current.Text, _current.Copy, _current.Number));
        History = h;
        FillHistory();
        _input.Clear();
        _browse = -1;
        _input.Focus();
    }

    /// <summary>Up/Down: older/newer lines from the history.</summary>
    void Browse(int step)
    {
        if (_input == null) return;
        var h = History;
        int next = Math.Clamp(_browse + step, -1, h.Count - 1);
        if (next == _browse) return;
        int keep = next;
        _input.Text = next < 0 ? "" : h[next].Line;
        _browse = keep;
        _input.CaretIndex = _input.Text.Length;
    }

    void CopyResult()
    {
        if (_current == null || _hint == null) return;
        Copy(_current.Copy);
    }

    void Copy(string text)
    {
        if (_hint == null) return;
        try
        {
            Clipboard.SetText(text);
            _hint.Text = L.F("Copiado: {0}", text);
            _hint.Foreground = R("NightGold");
            _copied.Stop();
            _copied.Start();
        }
        catch (Exception ex) { Log.Write("calc_copy_failed " + ex.Message); }
    }

    // ================= history =================

    void FillHistory()
    {
        if (_history == null) return;
        _history.Children.Clear();
        foreach (var (line, text, copy, _) in History.Take(Shown))
        {
            var expr = T(11.5, "NightMuted", "SmallFont");
            expr.Text = line;
            expr.VerticalAlignment = VerticalAlignment.Center;
            expr.Cursor = Cursors.Hand;
            expr.ToolTip = L.T("Volver a esta operación");
            Clickable(expr, () =>
            {
                if (_input == null) return;
                _input.Text = line;
                _input.CaretIndex = line.Length;
                _input.Focus();
            });
            var res = T(12.5, "NightSecondary");
            res.Text = "= " + text;
            res.Margin = new Thickness(10, 0, 0, 0);
            res.Cursor = Cursors.Hand;
            res.ToolTip = L.F("Copiar {0}", copy);
            res.MaxWidth = 150;
            Clickable(res, () => Copy(copy));
            DockPanel.SetDock(res, Dock.Right);
            _history.Children.Add(new DockPanel { Margin = new Thickness(0, 1, 0, 1), Children = { res, expr } });
        }
        _history.Visibility = _history.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_history.Children.Count > 0)
            _history.Children.Insert(0, new Border { Height = 1, Background = R("NightHairline"), Margin = new Thickness(0, 0, 0, 5) });
    }

    // ================= keypad =================

    /// <summary>The keypad's decimal key: "." in English, "," otherwise (what the calculator reads as decimal).</summary>
    static string DecimalKey => L.Lang == "en" ? "." : ",";

    UIElement BuildKeypad()
    {
        string[,] keys =
        {
            { "C", "⌫", "%", "÷" },
            { "7", "8", "9", "×" },
            { "4", "5", "6", "−" },
            { "1", "2", "3", "+" },
            { "( )", "0", DecimalKey, "=" },
        };
        var grid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        for (int c = 0; c < 4; c++) grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (int r = 0; r < 5; r++) grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
        double corner = Math.Min(Themes.Current.Corner, 9);
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 4; c++)
            {
                var key = keys[r, c];
                bool op = c == 3 || key is "%" or "( )";
                bool equals = key == "=";
                var label = T(equals ? 18 : 15.5, equals ? "NightInk" : op ? "NightGold" : key is "C" or "⌫" ? "NightRed" : "NightText", "TextFont");
                label.Text = key;
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.VerticalAlignment = VerticalAlignment.Center;
                Brush normal = equals ? R("NightGold") : R("NightHover");
                var b = new Border
                {
                    Background = normal, CornerRadius = new CornerRadius(corner), Margin = new Thickness(2.5), Cursor = Cursors.Hand,
                    Child = label,
                };
                if (!equals)
                {
                    b.MouseEnter += (_, _) => b.Background = R("NightHairline");
                    b.MouseLeave += (_, _) => b.Background = normal;
                }
                else
                {
                    b.MouseEnter += (_, _) => b.Opacity = 0.85;
                    b.MouseLeave += (_, _) => b.Opacity = 1;
                }
                Clickable(b, () => Press(key));
                Grid.SetRow(b, r);
                Grid.SetColumn(b, c);
                grid.Children.Add(b);
            }
        return grid;
    }

    void Press(string key)
    {
        if (_input == null) return;
        var box = _input;
        switch (key)
        {
            case "=": Commit(); return;
            case "C": box.Clear(); break;
            case "⌫":
                if (box.SelectionLength > 0) box.SelectedText = "";
                else if (box.CaretIndex > 0)
                {
                    int at = box.CaretIndex - 1;
                    box.Text = box.Text.Remove(at, 1);
                    box.CaretIndex = at;
                }
                break;
            case "( )":
            {
                // "(" unless there is an open one to close
                var before = box.Text[..box.CaretIndex];
                int open = before.Count(ch => ch == '(') - before.Count(ch => ch == ')');
                bool close = open > 0 && before.Length > 0 && (char.IsDigit(before[^1]) || before[^1] is ')' or '%' || char.IsLetter(before[^1]));
                Insert(close ? ")" : "(");
                break;
            }
            default:
                Insert(key switch { "÷" => " / ", "×" => " * ", "−" => " - ", "+" => " + ", _ => key });
                break;
        }
        box.Focus();
    }

    void Insert(string text)
    {
        if (_input == null) return;
        var box = _input;
        // operators: no double spaces
        if (text.StartsWith(' ') && box.CaretIndex > 0 && box.Text[box.CaretIndex - 1] == ' ') text = text.TrimStart();
        int at = box.CaretIndex;
        if (box.SelectionLength > 0) { at = box.SelectionStart; box.SelectedText = ""; }
        box.Text = box.Text.Insert(at, text);
        box.CaretIndex = at + text.Length;
    }

    // ================= menu =================

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Check(L.T("Mostrar el teclado"), Keypad, () => { Set("keypad", !Keypad); Rebuild(); }));
        menu.Items.Add(Menus.Item(L.T("Ejemplos…"), "\uE897", ShowExamples));
        if (History.Count > 0)
            menu.Items.Add(Menus.Item(L.T("Borrar el historial"), "\uE74D", () => { History = []; FillHistory(); Evaluate(); }));
    }

    void ShowExamples()
    {
        var w = Ui.Dialog(Host, L.T("Ejemplos de la calculadora"), 470);
        // each language's examples use its own keywords and number style (Spanish ones work everywhere)
        string Dm(int d, int m) => Calculator.MonthFirstDates ? $"{m}/{d}" : $"{d}/{m}";
        string[] codes = L.Lang switch
        {
            "en" =>
            [
                "1,250.5 * 3", "350 - 15%", "(2 + 3)^2   sqrt(2)", "ans * 2", "5 GB in MB   100 Mb in MB",
                "72 F in C   10 km in miles", "1 h 30 min in min", "100 USD in EUR   50 € in $",
                "today + 45 days   tomorrow + 2 months", $"days until {Dm(15, 3)}   days since 1/1", $"{Dm(24, 12)}/2026 - today",
            ],
            "fr" =>
            [
                "1 250,5 * 3", "350 - 15%", "(2 + 3)^2   racine(2)", "ans * 2", "5 Go en Mo   100 Mb en Mo",
                "72 F en C   10 km en miles", "1 h 30 min en min", "100 USD en EUR   50 € en $",
                "aujourd'hui + 45 jours   demain + 2 mois", "jours jusqu'au 15/03   jours depuis 1/1", "24/12/2026 - aujourd'hui",
            ],
            _ =>
            [
                "1.250,5 * 3", "350 - 15%", "(2 + 3)^2   raiz(2)", "ans * 2", "5 GB en MB   100 Mb en MB",
                "72 F en C   10 km en millas", "1 h 30 min en min", "100 USD en EUR   50 € en $",
                "hoy + 45 días   mañana + 2 meses", "días hasta 15/03   días desde 1/1", "24/12/2026 - hoy",
            ],
        };
        string[] whats =
        [
            L.T("punto de miles y coma decimal"),
            L.T("quitar o sumar un porcentaje"),
            L.T("paréntesis, potencias y funciones"),
            L.T("el último resultado"),
            L.T("datos (B bytes, b bits)"),
            L.T("temperatura, longitud, peso, volumen…"),
            L.T("tiempo"),
            L.T("monedas, con el cambio del BCE"),
            L.T("fechas"),
            L.T("días que faltan o que han pasado"),
            L.T("diferencia entre fechas"),
        ];
        var rows = codes.Zip(whats).ToArray();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (int i = 0; i < rows.Length; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition());
            var code = new TextBlock { Text = rows[i].First, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12.5, Margin = new Thickness(0, 4, 16, 4) };
            var what = new TextBlock { Text = rows[i].Second, Foreground = Ui.Res("FgDim"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
            Grid.SetRow(code, i);
            Grid.SetRow(what, i);
            Grid.SetColumn(what, 1);
            grid.Children.Add(code);
            grid.Children.Add(what);
        }
        Ui.Chrome(w, new StackPanel
        {
            Margin = new Thickness(20, 16, 20, 18),
            Children =
            {
                grid,
                new TextBlock { Text = L.T("Enter guarda el resultado; ↑ y ↓ recorren el historial; clic en un resultado lo copia."), Foreground = Ui.Res("FgDim"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) },
                Ui.Buttons(w, L.T("Cerrar"), cancelText: null),
            },
        });
        w.ShowDialog();
    }

    public override void Dispose()
    {
        _copied.Stop();
        Rates.Changed -= OnRates;
    }
}
