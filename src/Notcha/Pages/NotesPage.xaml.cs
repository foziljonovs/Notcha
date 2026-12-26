namespace Notcha.Pages;

public partial class NotesPage : UserControl, IPage
{
    Note? cur; bool quiet;
    public NotesPage() => InitializeComponent();
    public void Shown() { cur ??= Store.Data.Notes.FirstOrDefault(); Refresh(); Load(); }
    public void Hidden()
    {
        if (Store.Data.Notes.RemoveAll(n => string.IsNullOrWhiteSpace(n.Text)) > 0) Store.Save();
        if (cur != null && !Store.Data.Notes.Contains(cur)) cur = null;
    }
    public void FocusInput() { Editor.Focus(); Editor.CaretIndex = Editor.Text.Length; }

    void Refresh() => List.ItemsSource = Store.Data.Notes.ToList();
    void Load() { quiet = true; Editor.Text = cur?.Text ?? ""; quiet = false; }
    void Add_Click(object s, RoutedEventArgs e)
    {
        cur = Store.Data.Notes.FirstOrDefault(n => string.IsNullOrWhiteSpace(n.Text));
        if (cur == null) Store.Data.Notes.Insert(0, cur = new());
        Refresh(); Load(); App.Notch.Activate(); Editor.Focus();
    }
    void Note_Click(object s, MouseButtonEventArgs e) { cur = Ui.Item<Note>(s); Load(); FocusInput(); }
    void Delete_Click(object s, RoutedEventArgs e)
    {
        var n = Ui.Item<Note>(s); Store.Data.Notes.Remove(n); if (cur == n) cur = Store.Data.Notes.FirstOrDefault();
        Store.Save(); Refresh(); Load();
    }
    void Editor_TextChanged(object s, TextChangedEventArgs e)
    {
        if (quiet) return;
        if (cur == null) { Store.Data.Notes.Insert(0, cur = new()); Refresh(); }
        cur.Text = Editor.Text; cur.Edited = DateTime.Now; Store.Save();
    }
}
