using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AnotherSurface.Windows;

namespace AnotherSurface.App;

public partial class MemoCharacterWindow : Window
{
    private enum Mode { Roaming, Previewing, Reading }
    private const double StepDistance = 3;
    private static readonly TimeSpan WalkInterval = TimeSpan.FromMilliseconds(85);
    private readonly ObservableCollection<MemoEntry> _notes;
    private readonly BitmapImage _idle = LoadFrame("idle");
    private readonly BitmapImage[] _right = LoadWalk("right"), _left = LoadWalk("left");
    private readonly DispatcherTimer _walk = new(DispatcherPriority.Background) { Interval = WalkInterval };
    private readonly DispatcherTimer _leave = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private Mode _mode;
    private double _petX;
    private int _direction, _step, _stepsRemaining;
    private long _restUntil;
    private nint _handle;

    internal MemoCharacterWindow(ObservableCollection<MemoEntry> notes, Func<MemoEntry> createNote)
    {
        InitializeComponent();
        _notes = notes;
        BubbleNotes.Attach(notes, createNote, compact: true);
        _petX = SystemParameters.WorkArea.Left + SystemParameters.WorkArea.Width * .25;
        Sprite.Source = _idle;
        PositionWithPet();
        _walk.Tick += Walk;
        _leave.Tick += (_, _) =>
        {
            _leave.Stop();
            if (!IsMouseOver && _mode == Mode.Previewing) SetMode(Mode.Roaming);
        };
        Loaded += (_, _) =>
        {
            _handle = new WindowInteropHelper(this).Handle;
            LowerToDesktop();
            if (_mode == Mode.Roaming) _walk.Start();
        };
        Closed += (_, _) =>
        {
            _walk.Stop();
            _leave.Stop();
            BubbleNotes.Detach();
            SystemParameters.StaticPropertyChanged -= WorkAreaChanged;
        };
        SystemParameters.StaticPropertyChanged += WorkAreaChanged;
    }

    private static BitmapImage LoadFrame(string frame)
    {
        var image = new BitmapImage(new Uri($"pack://application:,,,/Assets/Brand/Memo/{frame}.png"));
        image.Freeze();
        return image;
    }
    private static BitmapImage[] LoadWalk(string side) =>
        Enumerable.Range(0, 8).SelectMany(i => new[]
        {
            LoadFrame($"{side}-{i}"), LoadFrame($"{side}-{i}-half")
        }).ToArray();

    private void WorkAreaChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea)) Dispatcher.InvokeAsync(PositionWithPet);
    }

    private void Walk(object? sender, EventArgs e)
    {
        if (_mode != Mode.Roaming) return;
        var restRemaining = _restUntil - Environment.TickCount64;
        if (restRemaining > 0)
        {
            _walk.Interval = TimeSpan.FromMilliseconds(restRemaining);
            return;
        }
        if (_step == 0)
        {
            var iconHost = DesktopOverlayOrder.FindIconHost();
            DesktopOverlayOrder.PlaceAboveIcons(_handle, iconHost);
            if (DesktopOverlayOrder.CoveredByForeground(_handle, iconHost))
            {
                _walk.Interval = TimeSpan.FromSeconds(1);
                return;
            }
            _walk.Interval = WalkInterval;
        }
        var area = SystemParameters.WorkArea;
        double rightEdge = Math.Max(area.Left, area.Right - Pet.Width);
        if (_stepsRemaining == 0)
        {
            _stepsRemaining = Random.Shared.Next(32, 97);
            if (_petX <= area.Left) _direction = 1;
            else if (_petX >= rightEdge) _direction = -1;
            else _direction = Random.Shared.Next(2) == 0 ? -1 : 1;
        }

        _petX = Math.Clamp(_petX + _direction * StepDistance, area.Left, rightEdge);
        PositionWithPet();
        if (--_stepsRemaining == 0 || _petX == area.Left || _petX == rightEdge)
        {
            _stepsRemaining = _step = 0;
            Sprite.Source = _idle;
            int restMs = Random.Shared.Next(1500, 4001);
            _restUntil = Environment.TickCount64 + restMs;
            _walk.Interval = TimeSpan.FromMilliseconds(restMs);
            return;
        }
        var frames = _direction > 0 ? _right : _left;
        Sprite.Source = frames[_step];
        _step = (_step + 1) % frames.Length;
    }

    private void PositionWithPet()
    {
        var area = SystemParameters.WorkArea;
        _petX = Math.Clamp(_petX, area.Left, Math.Max(area.Left, area.Right - Pet.Width));
        Left = Math.Clamp(_petX + (Pet.Width - Width) / 2, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = area.Bottom - Height - 6;
        Pet.Margin = new Thickness(_petX - Left, 0, 0, 0);
    }

    private void LowerToDesktop()
    {
        if (_handle != 0) DesktopOverlayOrder.PlaceAboveIcons(_handle, DesktopOverlayOrder.FindIconHost());
    }

    private void SetMode(Mode mode)
    {
        _mode = mode;
        _leave.Stop();
        bool roaming = mode == Mode.Roaming;
        Width = roaming ? Pet.Width : 330;
        Height = roaming ? 80 : 335;
        PositionWithPet();
        Balloon.Visibility = Tail.Visibility = roaming ? Visibility.Collapsed : Visibility.Visible;
        if (roaming)
        {
            BubbleNotes.ShowList();
            LowerToDesktop();
            _walk.Interval = TimeSpan.FromMilliseconds(Math.Max(WalkInterval.TotalMilliseconds,
                _restUntil - Environment.TickCount64));
            _walk.Start();
        }
        else
        {
            _walk.Stop();
            Sprite.Source = _idle;
        }
    }

    private void Character_Enter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _leave.Stop();
        if (_mode == Mode.Roaming) SetMode(Mode.Previewing);
    }
    private void Character_Leave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_mode == Mode.Previewing) _leave.Start();
    }
    private void PinBalloon()
    {
        if (_mode == Mode.Reading) return;
        SetMode(Mode.Reading);
        Activate();
    }
    private void Balloon_MouseDown(object sender, MouseButtonEventArgs e) => PinBalloon();
    private void Pet_Click(object sender, MouseButtonEventArgs e)
    {
        PinBalloon();
        if (_notes.Count == 0) BubbleNotes.AddNote();
        else BubbleNotes.ShowList();
    }
    private void Character_Deactivated(object? sender, EventArgs e)
    {
        if (_mode == Mode.Reading) SetMode(Mode.Roaming);
    }
    private void Character_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { SetMode(Mode.Roaming); e.Handled = true; }
    }
}
