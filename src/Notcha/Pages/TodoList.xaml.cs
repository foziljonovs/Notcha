namespace Notcha.Pages;

/// <summary>Vazifalar ro'yxati: bosh sahifa va Vazifalar sahifasi uchun umumiy.</summary>
public partial class TodoList : UserControl
{
    public bool OnlyOpen { get; init; }
    public bool Compact { get; init; }
    public event Action<TodoItem>? BellClicked;

    public TodoList()
    {
        InitializeComponent();
        ReminderService.TodosChanged += Refresh; Loaded += (_, _) => Refresh();
        List.ItemContainerGenerator.StatusChanged += (_, _) => { if (List.ItemContainerGenerator.Status == System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated) Dispatcher.BeginInvoke(DispatcherPriority.Loaded, Decorate); };
    }

    public static bool Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var (t, due) = DueParser.Parse(text, DateTime.Now);
        Store.Data.Todos.Insert(0, new() { Text = t, Due = due }); ReminderService.NotifyTodos(); return true;
    }

    public void Refresh() => List.ItemsSource = Store.Data.Todos.Where(t => !OnlyOpen || !t.Done).OrderBy(t => t.Done).ThenBy(t => t.Due ?? DateTime.MaxValue).ToList();

    void Decorate()
    {
        foreach (var i in List.Items)
        {
            if (List.ItemContainerGenerator.ContainerFromItem(i) is not ContentPresenter p || i is not TodoItem t) continue;
            p.ApplyTemplate();
            var due = (TextBlock)p.ContentTemplate.FindName("Due", p); var bell = (Button)p.ContentTemplate.FindName("Bell", p);
            due.Text = t.Due is { } d ? Fmt.Due(d) : ""; due.Res(TextBlock.ForegroundProperty, t.Due < DateTime.Now ? "Red" : "Accent");
            bell.Show(!Compact && !t.Done);
        }
    }
    void Done_Click(object s, RoutedEventArgs e) => ReminderService.NotifyTodos();
    void Delete_Click(object s, RoutedEventArgs e) { Store.Data.Todos.Remove(Ui.Item<TodoItem>(s)); ReminderService.NotifyTodos(); }
    void Bell_Click(object s, RoutedEventArgs e) => BellClicked?.Invoke(Ui.Item<TodoItem>(s));
}
