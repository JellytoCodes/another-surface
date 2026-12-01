using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace AnotherSurface.App;

public partial class NotesPanel : System.Windows.Controls.UserControl
{
    private ObservableCollection<MemoEntry>? _notes;
    private Func<MemoEntry>? _createNote;
    public NotesPanel() => InitializeComponent();

    internal void Attach(ObservableCollection<MemoEntry> notes, Func<MemoEntry> createNote, bool compact = false)
    {
        Detach();
        _notes = notes;
        _createNote = createNote;
        if (compact)
        {
            var recent = new ListCollectionView(notes);
            recent.SortDescriptions.Add(new(nameof(MemoEntry.UpdatedAt), ListSortDirection.Descending));
            recent.SortDescriptions.Add(new(nameof(MemoEntry.Number), ListSortDirection.Descending));
            recent.IsLiveSorting = true;
            Rows.ItemsSource = recent;
        }
        else Rows.ItemsSource = notes;
        ListTitle.Text = compact ? "최근 메모" : "내 메모";
        ManageButtons.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        notes.CollectionChanged += CollectionChanged;
        ShowList();
        Refresh();
    }

    internal void Detach()
    {
        if (_notes != null) _notes.CollectionChanged -= CollectionChanged;
        _notes = null;
        _createNote = null;
        if (Rows.ItemsSource is ListCollectionView recent) recent.DetachFromSourceCollection();
        Rows.ItemsSource = null;
        EditPanel.DataContext = null;
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

    private void Refresh()
    {
        if (_notes == null) return;
        EmptyHint.Visibility = _notes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (EditPanel.DataContext is not MemoEntry entry) return;
        int index = _notes.IndexOf(entry);
        if (index < 0) ShowList();
        MoveUp.IsEnabled = index > 0;
        MoveDown.IsEnabled = index >= 0 && index < _notes.Count - 1;
    }

    internal void ShowList()
    {
        EditPanel.Visibility = Visibility.Collapsed;
        EditPanel.DataContext = null;
        ListViewPanel.Visibility = Visibility.Visible;
        RowsScroll.ScrollToTop();
    }

    private void Edit(MemoEntry entry, bool isNew = false)
    {
        EditPanel.DataContext = entry;
        ListViewPanel.Visibility = Visibility.Collapsed;
        EditPanel.Visibility = Visibility.Visible;
        Refresh();
        var input = isNew ? TitleEditor : Editor;
        input.Focus();
        input.CaretIndex = input.Text.Length;
    }

    internal void AddNote()
    {
        if (_createNote != null) Edit(_createNote(), isNew: true);
    }

    private void Read_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: MemoEntry entry }) Edit(entry);
    }
    private void Back_Click(object sender, RoutedEventArgs e) => ShowList();
    private void Add_Click(object sender, RoutedEventArgs e) => AddNote();
    private void Up_Click(object sender, RoutedEventArgs e) => Move(-1);
    private void Down_Click(object sender, RoutedEventArgs e) => Move(1);
    private void Move(int offset)
    {
        if (_notes == null || EditPanel.DataContext is not MemoEntry entry) return;
        int from = _notes.IndexOf(entry), to = from + offset;
        if (from >= 0 && to >= 0 && to < _notes.Count) _notes.Move(from, to);
    }
    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (EditPanel.DataContext is MemoEntry entry &&
            System.Windows.MessageBox.Show(Window.GetWindow(this), "이 메모를 삭제할까요?", "메모 삭제",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            _notes?.Remove(entry);
    }
}
