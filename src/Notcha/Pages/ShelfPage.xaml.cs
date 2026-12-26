using CommunityToolkit.Mvvm.ComponentModel;

namespace Notcha.Pages;

public sealed partial class ShelfFile : ObservableObject
{
    public required string Path { get; init; }
    public required string Name { get; init; }
    public required string Info { get; init; }
    [ObservableProperty] public partial BitmapSource? Image { get; set; }
}

public partial class ShelfPage : UserControl, IPage
{
    public static bool DraggingOut { get; private set; }
    Point start; bool armed;

    public ShelfPage() { InitializeComponent(); PreviewMouseLeftButtonDown += (_, e) => { start = e.GetPosition(this); armed = true; }; PreviewMouseLeftButtonUp += (_, _) => armed = false; }
    public void Shown() => Refresh();

    void Refresh()
    {
        var files = Store.Data.Shelf.Select(p =>
        {
            var dir = Directory.Exists(p); var f = new FileInfo(p);
            var x = new ShelfFile { Path = p, Name = Path.GetFileName(p.TrimEnd('\\')) is { Length: > 0 } n ? n : p, Info = dir ? "Jild" : f.Exists ? Fmt.Size(f.Length) : "Topilmadi" }; Load(x); return x;
        }).ToList();
        List.ItemsSource = files; Count.Text = files.Count.ToString(); Empty.Show(files.Count == 0); Full.Show(files.Count > 0);
    }
    static async void Load(ShelfFile f) => f.Image = await Images.IconAsync(f.Path);

    void Drag(DependencyObject src, IEnumerable<string> paths, MouseEventArgs e)
    {
        if (!armed || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - start).Length < 6) return;
        armed = false; var f = paths.Where(p => File.Exists(p) || Directory.Exists(p)).ToArray(); if (f.Length == 0) return;
        DraggingOut = true; Mouse.Capture(null);
        try { DragDrop.DoDragDrop(src, new DataObject(DataFormats.FileDrop, f), DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link); }
        finally { DraggingOut = false; }
        Refresh();
    }
    void File_MouseMove(object s, MouseEventArgs e) => Drag((DependencyObject)s, [Ui.Item<ShelfFile>(s).Path], e);
    void All_MouseMove(object s, MouseEventArgs e) => Drag((DependencyObject)s, Store.Data.Shelf, e);
    void File_Open(object s, MouseButtonEventArgs e) => Sys.Open(Ui.Item<ShelfFile>(s).Path);
    void Reveal_Click(object s, RoutedEventArgs e) => Sys.Reveal(Ui.Item<ShelfFile>(s).Path);
    void Remove_Click(object s, RoutedEventArgs e) { Store.Data.Shelf.Remove(Ui.Item<ShelfFile>(s).Path); Store.Save(); Refresh(); }
    void Clear_Click(object s, RoutedEventArgs e) { Store.Data.Shelf.Clear(); Store.Save(); Refresh(); }
    void Copy_Click(object s, RoutedEventArgs e) { if (ClipboardService.Copy(new() { Files = [.. Store.Data.Shelf] })) App.Notch.Toast("check", "Nusxalandi"); }
}
