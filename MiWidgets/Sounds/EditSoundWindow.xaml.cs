using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace MiWidgets.Sounds;

public partial class EditSoundWindow : Window
{
    readonly AudioEngine _audio;
    readonly Sound _preview = new();

    public string SoundName => NameBox.Text.Trim();
    public string AudioPath => AudioBox.Text.Trim().Trim('"');
    public string ImagePath => ImageBox.Text.Trim().Trim('"');
    public int Volume => (int)VolumeSlider.Value;

    public EditSoundWindow(Sound? s, AudioEngine audio)
    {
        InitializeComponent();
        var body = (UIElement)Content;
        Content = null;
        Ui.Chrome(this, body);
        _audio = audio;
        Title = s == null ? L.T("Añadir sonido") : L.T("Editar sonido");
        NameBox.Text = s?.Name ?? "";
        AudioBox.Text = s?.AudioPath ?? "";
        ImageBox.Text = s?.ImagePath ?? "";
        VolumeSlider.Value = s?.Volume ?? 100;
        VolumeLabel.Text = (int)VolumeSlider.Value + "%";
        UpdatePreview();
        Loaded += (_, _) => NameBox.Focus();
        Closed += (_, _) => _audio.Stop(_preview);
    }

    void BrowseAudio_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = L.T("Audio") + "|" + string.Join(";", SoundboardWindow.AudioExts.Select(x => "*" + x)) + "|" + L.T("Todos") + "|*.*",
        };
        if (File.Exists(AudioPath)) dlg.InitialDirectory = Path.GetDirectoryName(AudioPath);
        if (dlg.ShowDialog(this) != true) return;
        SetAudio(dlg.FileName);
    }

    void SetAudio(string path)
    {
        AudioBox.Text = path;
        if (string.IsNullOrWhiteSpace(NameBox.Text))
            NameBox.Text = Path.GetFileNameWithoutExtension(path);
    }

    void BrowseImage_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = L.T("Imágenes") + "|" + string.Join(";", SoundboardWindow.ImageExts.Select(x => "*" + x)) + "|" + L.T("Todos") + "|*.*",
        };
        if (File.Exists(ImagePath)) dlg.InitialDirectory = Path.GetDirectoryName(ImagePath);
        else if (File.Exists(AudioPath)) dlg.InitialDirectory = Path.GetDirectoryName(AudioPath);
        if (dlg.ShowDialog(this) == true) ImageBox.Text = dlg.FileName;
    }

    void ClearImage_Click(object sender, RoutedEventArgs e) => ImageBox.Text = "";

    void ImageBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => UpdatePreview();

    void UpdatePreview()
    {
        if (Preview == null) return;
        ImageSource? img = null;
        try
        {
            if (File.Exists(ImagePath))
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri(ImagePath);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.DecodePixelWidth = 192;
                bi.EndInit();
                img = bi;
            }
        }
        catch { }
        Preview.Background = img == null ? null : new ImageBrush(img) { Stretch = Stretch.UniformToFill };
        NoImageText.Visibility = img == null ? Visibility.Visible : Visibility.Collapsed;
    }

    void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (VolumeLabel != null) VolumeLabel.Text = (int)e.NewValue + "%";
    }

    void Preview_Click(object sender, RoutedEventArgs e)
    {
        _audio.Stop(_preview);
        _preview.AudioPath = AudioPath;
        _preview.Volume = Volume;
        try { _audio.Play(_preview); }
        catch (Exception ex) { Ui.Warn(this, ex.Message, L.T("No se puede reproducir")); }
    }

    void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        foreach (var f in files)
        {
            var ext = Path.GetExtension(f).ToLowerInvariant();
            if (SoundboardWindow.ImageExts.Contains(ext)) ImageBox.Text = f;
            else if (SoundboardWindow.AudioExts.Contains(ext)) SetAudio(f);
        }
    }

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(AudioPath))
        {
            Ui.Warn(this, L.T("Elige un archivo de audio."), Title);
            return;
        }
        if (string.IsNullOrEmpty(SoundName)) NameBox.Text = Path.GetFileNameWithoutExtension(AudioPath);
        DialogResult = true;
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
