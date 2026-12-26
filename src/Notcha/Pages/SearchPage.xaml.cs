namespace Notcha.Pages;

public partial class SearchPage : UserControl, IPage
{
    List<SearchHit> hits = []; int sel;
    public SearchPage() => InitializeComponent();
    public void FocusInput() { Query.Focus(); Query.SelectAll(); }
    public void Hidden() => Query.Clear();
    public void Begin(string text) { Query.Text = text; Dispatcher.BeginInvoke(DispatcherPriority.Input, () => { Query.Focus(); Query.CaretIndex = Query.Text.Length; }); }

    void Query_TextChanged(object s, TextChangedEventArgs e) { hits = SearchService.Find(Query.Text, App.Notch.Go); List.ItemsSource = hits; Select(0); Scroll.ScrollToTop(); }
    void Select(int i)
    {
        if (hits.Count == 0) return;
        sel = (i + hits.Count) % hits.Count; for (var k = 0; k < hits.Count; k++) hits[k].Selected = k == sel;
        (List.ItemContainerGenerator.ContainerFromIndex(sel) as FrameworkElement)?.BringIntoView();
    }
    static void Run(SearchHit h) { if (!h.KeepOpen) App.Notch.ClosePanel(true); h.Run(); }
    void Query_KeyDown(object s, KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.Up) { Select(sel + (e.Key == Key.Down ? 1 : -1)); e.Handled = true; }
        else if (e.Key == Key.Enter && sel < hits.Count) { Run(hits[sel]); e.Handled = true; }
    }
    void Hit_Click(object s, MouseButtonEventArgs e) => Run(Ui.Item<SearchHit>(s));
}
