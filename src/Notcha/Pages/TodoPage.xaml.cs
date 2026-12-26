namespace Notcha.Pages;

public partial class TodoPage : UserControl, IPage
{
    readonly TodoList list = new(); TodoItem? editing;

    public TodoPage()
    {
        InitializeComponent(); Todos.Content = list; ReminderService.TodosChanged += Update; Update();
        list.BellClicked += t => { editing = editing == t ? null : t; Bar(); };
    }
    public void Shown() { list.Refresh(); Update(); }
    public void Hidden() { editing = null; Bar(); }
    public void FocusInput() => Input.Focus();

    void Update()
    {
        Empty.Show(Store.Data.Todos.Count == 0); Clear.Show(Store.Data.Todos.Any(t => t.Done));
        if (editing != null && (editing.Done || !Store.Data.Todos.Contains(editing))) { editing = null; Bar(); }
    }
    void Bar()
    {
        DueBar.Children.Clear(); if (!DueBar.Show(editing != null)) return;
        var t = editing!; var now = DateTime.Now;
        void Set(DateTime? d) { t.Due = d; t.Notified = false; editing = null; Bar(); ReminderService.NotifyTodos(); }
        DueBar.Children.Add(new Icon { Kind = "bell", Size = 16, Margin = new(4, 0, 12, 0) }.Res(Icon.ForegroundProperty, "Accent"));
        DueBar.Children.Add(Ui.Chip("30 daq", () => Set(DateTime.Now.AddMinutes(30)))); DueBar.Children.Add(Ui.Chip("1 soat", () => Set(DateTime.Now.AddHours(1))));
        if (now.Hour < 18) DueBar.Children.Add(Ui.Chip("18:00", () => Set(DateTime.Today.AddHours(18))));
        DueBar.Children.Add(Ui.Chip("Ertaga 9:00", () => Set(DateTime.Today.AddDays(1).AddHours(9))));
        var box = new TextBox { Style = Ui.Style("Input"), Width = 160, Height = 34 }; Ui.SetHint(box, "juma 14:30"); Ui.SetRadius(box, new(17));
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { if (DueParser.Parse(box.Text, DateTime.Now).Due is { } d) Set(d); else box.SelectAll(); } };
        DueBar.Children.Add(box);
        if (t.Due != null) { var b = Ui.Chip("", () => Set(null)); b.Content = new Icon { Kind = "x", Size = 15 }; b.ToolTip = "Eslatmani olib tashlash"; b.Margin = new(6, 0, 0, 0); DueBar.Children.Add(b); }
    }
    void Input_TextChanged(object s, TextChangedEventArgs e)
    {
        var due = DueParser.Parse(Input.Text, DateTime.Now).Due; if (DueChip.Show(due != null)) DueText.Text = Fmt.Due(due!.Value);
    }
    void Input_KeyDown(object s, KeyEventArgs e) { if (e.Key == Key.Enter && TodoList.Add(Input.Text)) Input.Clear(); }
    void Clear_Click(object s, RoutedEventArgs e) { Store.Data.Todos.RemoveAll(t => t.Done); ReminderService.NotifyTodos(); }
}
