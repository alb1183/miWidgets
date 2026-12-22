using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace MiWidgets.Sounds;

/// <summary>The soundboard's settings dialog: grid size and re-importing.</summary>
class SoundboardSettings
{
    readonly Window _w;
    readonly TextBox _rows, _cols;
    readonly SoundboardConfig _cfg;

    public int Rows { get; private set; }
    public int Columns { get; private set; }
    /// <summary>"standalone" (SimpleSoundboard) or "amplitude"; null to just save.</summary>
    public string? ReimportFrom { get; private set; }

    public SoundboardSettings(Window owner, SoundboardConfig cfg)
    {
        _cfg = cfg;
        _w = Ui.Dialog(owner, L.T("Ajustes del Soundboard"), 420);
        _rows = new TextBox { Text = cfg.Rows.ToString() };
        _cols = new TextBox { Text = cfg.Columns.ToString() };

        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = new GridLength(12) }, new ColumnDefinition() } };
        var r = new StackPanel { Children = { Ui.Label(L.T("Filas")), _rows } };
        var c = new StackPanel { Children = { Ui.Label(L.T("Columnas")), _cols } };
        Grid.SetColumn(c, 2);
        grid.Children.Add(r);
        grid.Children.Add(c);

        var reimport = IconButton("\uE896", L.T("Importar de nuevo desde Amplitude Soundboard"));
        reimport.IsEnabled = AmplitudeImporter.Available;
        reimport.Margin = new Thickness(0, 0, 0, 6);
        reimport.Click += (_, _) =>
        {
            if (!Ui.Confirm(_w, L.T("Esto reemplaza TODAS las carpetas y sonidos actuales por los de Amplitude Soundboard.\n¿Continuar?"),
                    L.T("Importar"), L.T("Reemplazar"))) return;
            ReimportFrom = "amplitude";
            _w.DialogResult = true;
        };
        var reimportStandalone = IconButton("\uE896", L.T("Importar de nuevo desde Soundboard"));
        reimportStandalone.IsEnabled = SoundboardConfig.StandaloneAvailable;
        reimportStandalone.Margin = new Thickness(0, 0, 0, 6);
        reimportStandalone.Click += (_, _) =>
        {
            if (!Ui.Confirm(_w, L.T("Esto reemplaza TODAS las carpetas y sonidos actuales por los del Soundboard independiente.\n¿Continuar?"),
                    L.T("Importar"), L.T("Reemplazar"))) return;
            ReimportFrom = "standalone";
            _w.DialogResult = true;
        };
        var openData = IconButton("\uE838", L.T("Abrir carpeta de datos"));
        openData.Click += (_, _) => Process.Start("explorer.exe", SoundboardConfig.Dir);

        Ui.Chrome(_w, new StackPanel
        {
            Margin = new Thickness(20, 16, 20, 18),
            Children =
            {
                Ui.Label(L.T("Tamaño de la cuadrícula")), grid,
                Ui.Label(L.T("Datos"), 20), reimportStandalone, reimport, openData,
                Ui.Buttons(_w, L.T("Guardar"), Validate),
            },
        });
    }

    static Button IconButton(string glyph, string text) => new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Left,
        Padding = new Thickness(12, 8, 12, 8),
        Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                new TextBlock { Text = glyph, FontFamily = Ui.Icons, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) },
                new TextBlock { Text = text },
            },
        },
    };

    bool Validate()
    {
        if (!int.TryParse(_rows.Text, out var rows) || !int.TryParse(_cols.Text, out var cols) ||
            rows < 1 || cols < 1 || rows > 20 || cols > 20)
        {
            Ui.Warn(_w, L.T("Filas y columnas deben ser números entre 1 y 20."), L.T("Ajustes"));
            return false;
        }
        var all = _cfg.Folders.SelectMany(f => f.Sounds).ToList();
        int needRows = all.Count == 0 ? 1 : all.Max(s => s.Row) + 1;
        int needCols = all.Count == 0 ? 1 : all.Max(s => s.Col) + 1;
        if (rows < needRows || cols < needCols)
        {
            Ui.Warn(_w, L.F("Hay sonidos colocados hasta la fila {0} y columna {1}.\nMuévelos antes de reducir la cuadrícula.", needRows, needCols), L.T("Ajustes"));
            return false;
        }
        Rows = rows; Columns = cols;
        return true;
    }

    public bool? ShowDialog() => _w.ShowDialog();
}
