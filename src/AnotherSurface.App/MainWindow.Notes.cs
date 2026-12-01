using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using AnotherSurface.Core;

namespace AnotherSurface.App;

internal sealed class MemoEntry(MemoNote note) : INotifyPropertyChanged
{
    public MemoNote Snapshot { get; private set; } = note;
    public long Number => Snapshot.Number;
    public DateTimeOffset UpdatedAt => Snapshot.UpdatedAt;
    public string DefaultTitle => $"메모 ({Number})";
    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? DefaultTitle : Title.Trim();
    public string Title
    {
        get => Snapshot.Title;
        set
        {
            if (Title == value) return;
            Update(Snapshot with { Title = value }, nameof(Title));
            PropertyChanged?.Invoke(this, new(nameof(DisplayTitle)));
        }
    }

    public string Text
    {
        get => Snapshot.Text;
        set
        {
            if (Text == value) return;
            Update(Snapshot with { Text = value }, nameof(Text));
        }
    }

    private void Update(MemoNote edited, string property)
    {
        Snapshot = edited with { UpdatedAt = DateTimeOffset.UtcNow };
        PropertyChanged?.Invoke(this, new(property));
        PropertyChanged?.Invoke(this, new(nameof(UpdatedAt)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class MainWindow
{
    private readonly ObservableCollection<MemoEntry> _notes = [];
    private readonly DispatcherTimer _noteSaveTimer = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private MemoCharacterWindow? _memoCharacter;

    private void InitializeNotes()
    {
        foreach (var note in _settings.Memos)
        {
            var entry = new MemoEntry(note);
            _notes.Add(entry);
            entry.PropertyChanged += NoteEdited;
        }
        _notes.CollectionChanged += (_, change) =>
        {
            if (change.OldItems != null)
                foreach (MemoEntry entry in change.OldItems) entry.PropertyChanged -= NoteEdited;
            if (change.NewItems != null)
                foreach (MemoEntry entry in change.NewItems) entry.PropertyChanged += NoteEdited;
            NotesChanged();
        };
        PageNotes.Attach(_notes, CreateNote);
        ShowMemoCharacter.IsChecked = _settings.ShowMemoCharacter;
        _noteSaveTimer.Tick += async (_, _) =>
        {
            _noteSaveTimer.Stop();
            try { await _settingsStore.SaveAsync(_settings); }
            catch (Exception ex) { await ReportErrorAsync("메모를 저장하지 못했습니다.", ex); }
        };
    }

    private MemoEntry CreateNote()
    {
        var entry = new MemoEntry(new MemoNote(++_settings.LastMemoNumber, "", "", DateTimeOffset.UtcNow));
        _notes.Add(entry);
        return entry;
    }

    private void NoteEdited(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MemoEntry.UpdatedAt)) NotesChanged();
    }

    private void NotesChanged()
    {
        // Publish a new snapshot so an in-flight settings write can finish safely.
        _settings.Memos = _notes.Select(entry => entry.Snapshot).ToArray();
        _noteSaveTimer.Stop();
        _noteSaveTimer.Start();
    }

    private void ShowMemoCharacter_Click(object sender, RoutedEventArgs e)
    {
        _settings.ShowMemoCharacter = ShowMemoCharacter.IsChecked == true;
        UpdateMemoCharacter();
        NotesChanged();
    }

    private void UpdateMemoCharacter()
    {
        if (_settings.ShowMemoCharacter)
        {
            if (_memoCharacter != null) return;
            _memoCharacter = new MemoCharacterWindow(_notes, CreateNote);
            _memoCharacter.Show();
        }
        else
        {
            _memoCharacter?.Close();
            _memoCharacter = null;
        }
    }

    private void CloseNotes()
    {
        _noteSaveTimer.Stop();
        _memoCharacter?.Close();
        _memoCharacter = null;
        // App.ExitApplicationAsync flushes the current settings snapshot.
    }
}
