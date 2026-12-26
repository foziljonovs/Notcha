using System.ComponentModel;
using System.Windows.Data;

namespace Notcha.Pages;

public partial class ClipsPage : UserControl, IPage
{
    readonly ICollectionView view = new ListCollectionView(ClipboardService.Items); string kind = "";

    public ClipsPage()
    {
        InitializeComponent(); List.ItemsSource = view;
        view.Filter = o => o is ClipItem c && (kind == "" || c.Icon.StartsWith(kind)) && c.Title.Contains(Query.Text, StringComparison.CurrentCultureIgnoreCase);
        ClipboardService.Items.CollectionChanged += (_, _) => Dispatcher.BeginInvoke(Update); Update();
        foreach (var (k, icon, tip) in new[] { ("link", "link", "Havolalar"), ("image", "image", "Rasmlar"), ("file", "file", "Fayllar") })
        {
            var b = new Button { Style = Ui.Style("Tab"), Content = new Icon { Kind = icon }, ToolTip = tip };
            b.Click += (_, _) => { kind = kind == k ? "" : k; foreach (Button x in Filters.Children) Ui.SetOn(x, x == b && kind != ""); view.Refresh(); Update(); };
            Filters.Children.Add(b);
        }
    }
    public void FocusInput() => Query.Focus();
    void Update() => Empty.Show(view.IsEmpty);
    void Query_TextChanged(object s, TextChangedEventArgs e) { view.Refresh(); Update(); }
    void Item_Click(object s, MouseButtonEventArgs e) { var ok = ClipboardService.Copy(Ui.Item<ClipItem>(s)); App.Notch.Toast(ok ? "check" : "x", ok ? "Nusxalandi" : "Nusxalanmadi"); }
    void Pin_Click(object s, RoutedEventArgs e) => ClipboardService.TogglePin(Ui.Item<ClipItem>(s));
    void Delete_Click(object s, RoutedEventArgs e) => ClipboardService.Remove(Ui.Item<ClipItem>(s));
    void Clear_Click(object s, RoutedEventArgs e) => ClipboardService.Clear();
}
