using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace logsim
{
    // =========================== ENUMS ===========================
    public enum GateType
    {
        AND, OR, NOT, XOR, NAND, NOR
    }

    // =========================== COLORS & STYLES ===========================
    public static class Theme
    {
        // Пастельная цветовая палитра
        public static readonly Color MainBackground = Color.FromRgb(250, 248, 245); // Пастельный кремовый
        public static readonly Color PanelBackground = Color.FromRgb(245, 240, 235); // Светло-бежевый
        public static readonly Color TextColor = Color.FromRgb(80, 80, 90); // Мягкий темно-серый
        public static readonly Color BorderColor = Color.FromRgb(200, 195, 190); // Пастельный серый

        // Цвета для элементов - пастельные оттенки
        public static readonly Brush GateInactive = new SolidColorBrush(Color.FromRgb(220, 210, 200)); // Пастельный бежевый
        public static readonly Brush GateActive = new SolidColorBrush(Color.FromRgb(180, 220, 200)); // Пастельный мятный
        public static readonly Brush InputActive = new SolidColorBrush(Color.FromRgb(160, 220, 180)); // Пастельный зеленый
        public static readonly Brush InputInactive = new SolidColorBrush(Color.FromRgb(230, 225, 220)); // Очень светлый бежевый
        public static readonly Brush OutputActive = new SolidColorBrush(Color.FromRgb(220, 180, 200)); // Пастельный розовый
        public static readonly Brush OutputInactive = new SolidColorBrush(Color.FromRgb(240, 230, 225)); // Светло-розовый
        public static readonly Brush WireActive = new SolidColorBrush(Color.FromRgb(150, 200, 180)); // Пастельный бирюзовый
        public static readonly Brush WireInactive = new SolidColorBrush(Color.FromRgb(210, 205, 200)); // Пастельный серый
        public static readonly Brush ConnectionLine = new SolidColorBrush(Color.FromRgb(255, 200, 150)); // Пастельный персиковый
    }

    // =========================== MODELS ===========================
    public class LogicGate : INotifyPropertyChanged
    {
        private Point _position;
        private bool[] _inputValues = Array.Empty<bool>(); // ✅ Исправлено
        private bool _output;
        private Brush _color = Theme.GateInactive;

        public Guid Id { get; } = Guid.NewGuid();
        public GateType Type { get; }

        public Point Position
        {
            get => _position;
            set
            {
                _position = value;
                OnPropertyChanged();
            }
        }

        public bool[] InputValues
        {
            get => _inputValues;
            set
            {
                _inputValues = value;
                OnPropertyChanged();
                CalculateOutput();
            }
        }

        public bool Output
        {
            get => _output;
            set
            {
                _output = value;
                OnPropertyChanged();
                // Цвет вентиля всегда остается постоянным
            }
        }

        public Brush Color
        {
            get => _color;
            set
            {
                _color = value;
                OnPropertyChanged();
            }
        }

        public string Name => Type.ToString();
        public string DisplayText => Name;
        public List<Wire> OutputWires { get; } = new();
        public List<Wire> InputWires { get; } = new();
        public int InputCount => Type == GateType.NOT ? 1 : 2;

        public LogicGate(GateType type, Point position)
        {
            Type = type;
            Position = position;
            InputValues = new bool[InputCount];
        }

        public void CalculateOutput()
        {
            // Проверка безопасности массива
            if (InputValues == null || InputValues.Length < InputCount)
            {
                Output = false;
                return;
            }

            bool result = Type switch
            {
                GateType.AND when InputValues.Length >= 2 => InputValues[0] && InputValues[1],
                GateType.OR when InputValues.Length >= 2 => InputValues[0] || InputValues[1],
                GateType.NOT when InputValues.Length >= 1 => !InputValues[0],
                GateType.XOR when InputValues.Length >= 2 => InputValues[0] != InputValues[1],
                GateType.NAND when InputValues.Length >= 2 => !(InputValues[0] && InputValues[1]),
                GateType.NOR when InputValues.Length >= 2 => !(InputValues[0] || InputValues[1]),
                _ => false
            };

            Output = result;

            foreach (var wire in OutputWires)
            {
                wire.PropagateSignal();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class InputSource : INotifyPropertyChanged
    {
        private Point _position;
        private bool _value = true;
        private Brush _color = Theme.InputActive;

        public Guid Id { get; } = Guid.NewGuid();

        public Point Position
        {
            get => _position;
            set
            {
                _position = value;
                OnPropertyChanged();
            }
        }

        public bool Value
        {
            get => _value;
            set
            {
                if (_value == value) return;
                _value = value;
                OnPropertyChanged();
                Color = _value ? Theme.InputActive : Theme.InputInactive;
                OnPropertyChanged(nameof(Color));
                PropagateSignal();
            }
        }

        public Brush Color
        {
            get => _color;
            set
            {
                _color = value;
                OnPropertyChanged();
            }
        }

        public string Name => "IN"; // ✅ Изменено
        public string ValueText => Value ? "1" : "0";

        public List<Wire> OutputWires { get; } = new();

        public InputSource(Point position)
        {
            Position = position;
            Value = true;
        }

        public void PropagateSignal()
        {
            foreach (var wire in OutputWires)
            {
                wire.PropagateSignal();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class OutputDisplay : INotifyPropertyChanged
    {
        private Point _position;
        private bool _value;
        private Brush _color = Theme.OutputInactive;

        public Guid Id { get; } = Guid.NewGuid();

        public Point Position
        {
            get => _position;
            set
            {
                _position = value;
                OnPropertyChanged();
            }
        }

        public bool Value
        {
            get => _value;
            set
            {
                if (_value == value) return;
                _value = value;
                OnPropertyChanged();
                Color = _value ? Theme.OutputActive : Theme.OutputInactive;
                OnPropertyChanged(nameof(Color));
            }
        }

        public Brush Color
        {
            get => _color;
            set
            {
                _color = value;
                OnPropertyChanged();
            }
        }

        public string Name => "OUT"; // ✅ Изменено
        public string ValueText => Value ? "1" : "0";

        public Wire InputWire { get; set; }

        public OutputDisplay(Point position)
        {
            Position = position;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class Wire
    {
        private Path _visualPath;

        public Guid Id { get; } = Guid.NewGuid();
        public object Source { get; }
        public object Target { get; }
        public int? TargetInputIndex { get; }
        public Point StartPoint { get; private set; }
        public Point EndPoint { get; private set; }

        public Path VisualPath
        {
            get => _visualPath;
            set
            {
                _visualPath = value;
                UpdateVisualPath();
            }
        }

        public Wire(object source, object target, int? targetInputIndex = null)
        {
            Source = source;
            Target = target;
            TargetInputIndex = targetInputIndex;

            if (source is LogicGate sourceGate)
                sourceGate.OutputWires.Add(this);
            else if (source is InputSource sourceInput)
                sourceInput.OutputWires.Add(this);

            if (target is LogicGate targetGate)
                targetGate.InputWires.Add(this);
        }

        public void PropagateSignal()
        {
            bool signal = Source switch
            {
                LogicGate gate => gate.Output,
                InputSource input => input.Value,
                _ => false
            };

            // Цвет провода всегда остается постоянным (того же цвета что и вентили)
            if (VisualPath != null)
                VisualPath.Stroke = Theme.GateInactive;

            switch (Target)
            {
                case LogicGate targetGate when TargetInputIndex.HasValue:
                    if (TargetInputIndex.Value < targetGate.InputValues.Length)
                    {
                        targetGate.InputValues[TargetInputIndex.Value] = signal;
                        targetGate.CalculateOutput();
                    }
                    break;

                case OutputDisplay targetOutput:
                    targetOutput.Value = signal;
                    break;
            }
        }

        public void UpdatePosition(Point start, Point end)
        {
            StartPoint = start;
            EndPoint = end;
            UpdateVisualPath();
        }

        private void UpdateVisualPath()
        {
            if (VisualPath != null)
            {
                VisualPath.Data = CreateSmoothGeometry(StartPoint, EndPoint);
            }
        }

        public static PathGeometry CreateSmoothGeometry(Point start, Point end)
        {
            var dx = Math.Abs(end.X - start.X);
            var controlOffset = Math.Max(50, dx * 0.4);

            var control1 = new Point(start.X + controlOffset, start.Y);
            var control2 = new Point(end.X - controlOffset, end.Y);
            var segment = new BezierSegment(control1, control2, end, true);

            var figure = new PathFigure
            {
                StartPoint = start,
                IsClosed = false,
                IsFilled = false
            };
            figure.Segments.Add(segment);

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            return geometry;
        }
    }

    // =========================== TRUTH TABLE ROW ===========================
    public class TruthTableRow
    {
        public bool[] InputValues { get; set; }
        public bool[] OutputValues { get; set; }

        // Метод для получения значения входа по индексу
        public string GetInputValue(int index)
        {
            if (InputValues != null && index >= 0 && index < InputValues.Length)
                return InputValues[index] ? "1" : "0";
            return "0";
        }

        // Метод для получения значения выхода по индексу
        public string GetOutputValue(int index)
        {
            if (OutputValues != null && index >= 0 && index < OutputValues.Length)
                return OutputValues[index] ? "1" : "0";
            return "0";
        }
    }

    // =========================== VALUE CONVERTER ===========================
    public class IndexValueConverter : IValueConverter
    {
        public bool IsInput { get; set; }
        public int Index { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TruthTableRow row)
            {
                return IsInput ? row.GetInputValue(Index) : row.GetOutputValue(Index);
            }
            return "0";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // =========================== COMMANDS ===========================
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object parameter) => _execute();
    }

    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;
        private readonly Func<T, bool> _canExecute;

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public RelayCommand(Action<T> execute, Func<T, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter)
        {
            if (parameter is T typedParameter)
                return _canExecute?.Invoke(typedParameter) ?? true;
            if (parameter == null && !typeof(T).IsValueType)
                return _canExecute?.Invoke(default(T)) ?? true;
            return false;
        }

        public void Execute(object parameter)
        {
            if (parameter is T typedParameter)
                _execute(typedParameter);
            else if (parameter == null && !typeof(T).IsValueType)
                _execute(default(T));
        }
    }

    // =========================== VIEWMODEL ===========================
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly Random _random = new();
        private LogicGate _selectedGate;
        private bool _isConnecting;
        private object _connectionSource;

        public ObservableCollection<LogicGate> Gates { get; } = new();
        public ObservableCollection<InputSource> Inputs { get; } = new();
        public ObservableCollection<OutputDisplay> Outputs { get; } = new();
        public ObservableCollection<Wire> Wires { get; } = new();
        public ObservableCollection<TruthTableRow> TruthTable { get; } = new();

        public LogicGate SelectedGate
        {
            get => _selectedGate;
            set
            {
                _selectedGate = value;
                OnPropertyChanged();
            }
        }

        public bool IsConnecting
        {
            get => _isConnecting;
            set
            {
                _isConnecting = value;
                OnPropertyChanged();
            }
        }

        public ICommand AddGateCommand { get; }
        public ICommand AddInputCommand { get; }
        public ICommand AddOutputCommand { get; }
        public ICommand StartConnectionCommand { get; }
        public ICommand DeleteSelectedCommand { get; }
        public ICommand ClearAllCommand { get; }
        public ICommand RunSimulationCommand { get; }
        public ICommand ResetSimulationCommand { get; }
        public ICommand GenerateTruthTableCommand { get; }

        public MainViewModel()
        {
            AddGateCommand = new RelayCommand<GateType>(AddGate);
            AddInputCommand = new RelayCommand(AddInput);
            AddOutputCommand = new RelayCommand(AddOutput);
            StartConnectionCommand = new RelayCommand(() => IsConnecting = !IsConnecting);
            DeleteSelectedCommand = new RelayCommand(DeleteSelected);
            ClearAllCommand = new RelayCommand(ClearAll);
            RunSimulationCommand = new RelayCommand(RunSimulation);
            ResetSimulationCommand = new RelayCommand(ResetSimulation);
            GenerateTruthTableCommand = new RelayCommand(GenerateTruthTable);
        }

        public void AddGate(GateType gateType)
        {
            var position = new Point(200 + _random.Next(-50, 50), 150 + _random.Next(-50, 50));
            var gate = new LogicGate(gateType, position);
            Gates.Add(gate);
        }

        public void AddInput()
        {
            var position = new Point(50, 100 + Inputs.Count * 80);
            var input = new InputSource(position);
            Inputs.Add(input);
        }

        public void AddOutput()
        {
            var position = new Point(600, 100 + Outputs.Count * 80);
            var output = new OutputDisplay(position);
            Outputs.Add(output);
        }

        public void SetConnectionSource(object source)
        {
            _connectionSource = source;
        }

        public void CreateConnection(object target, int? inputIndex = null)
        {
            if (_connectionSource == null) return;

            var wire = new Wire(_connectionSource, target, inputIndex);
            Wires.Add(wire);
            UpdateWirePosition(wire);
            wire.PropagateSignal();

            _connectionSource = null;
            IsConnecting = false;
        }

        public void UpdateWirePosition(Wire wire)
        {
            var startPoint = GetOutputPoint(wire.Source);
            var endPoint = GetInputPoint(wire.Target, wire.TargetInputIndex);
            wire.UpdatePosition(startPoint, endPoint);
        }

        public void UpdateAllWires()
        {
            foreach (var wire in Wires)
            {
                UpdateWirePosition(wire);
            }
        }

        private Point GetOutputPoint(object element)
        {
            return element switch
            {
                LogicGate gate => new Point(gate.Position.X + 30, gate.Position.Y), // Правый край вентиля (ширина 60, центр X, правый край X+30)
                InputSource input => new Point(input.Position.X + 25, input.Position.Y), // Правый край круга (радиус 25)
                _ => new Point()
            };
        }

        private Point GetInputPoint(object element, int? inputIndex)
        {
            if (element is LogicGate gate)
            {
                return gate.InputCount switch
                {
                    1 => new Point(gate.Position.X - 30, gate.Position.Y), // Левый край вентиля (ширина 60, центр X, левый край X-30)
                    _ => inputIndex switch
                    {
                        0 => new Point(gate.Position.X - 30, gate.Position.Y - 12), // Левый край, верхний вход
                        1 => new Point(gate.Position.X - 30, gate.Position.Y + 12), // Левый край, нижний вход
                        _ => new Point(gate.Position.X - 30, gate.Position.Y)
                    }
                };
            }
            else if (element is OutputDisplay output)
            {
                return new Point(output.Position.X - 30, output.Position.Y); // Левый край круга (радиус 30)
            }
            return new Point();
        }

        public void DeleteSelected()
        {
            if (SelectedGate != null)
            {
                var gateToRemove = SelectedGate;
                SelectedGate = null;
                RemoveGate(gateToRemove);
            }
        }

        public void RemoveGate(LogicGate gate)
        {
            var wiresToRemove = Wires.Where(w => w.Source == gate || w.Target == gate).ToList();
            foreach (var wire in wiresToRemove)
            {
                // Удаляем провода из списков элементов
                if (wire.Source is LogicGate sourceGate)
                    sourceGate.OutputWires.Remove(wire);
                else if (wire.Source is InputSource sourceInput)
                    sourceInput.OutputWires.Remove(wire);

                if (wire.Target is LogicGate targetGate)
                    targetGate.InputWires.Remove(wire);
                else if (wire.Target is OutputDisplay targetOutput)
                    targetOutput.InputWire = null;

                Wires.Remove(wire);
            }
            Gates.Remove(gate);
        }

        public void ClearAll()
        {
            Gates.Clear();
            Inputs.Clear();
            Outputs.Clear();
            Wires.Clear();
            TruthTable.Clear();
        }

        public void RunSimulation()
        {
            foreach (var input in Inputs)
            {
                input.PropagateSignal();
            }
        }

        public void ResetSimulation()
        {
            foreach (var input in Inputs)
            {
                input.Value = false;
            }
            foreach (var gate in Gates)
            {
                gate.InputValues = new bool[gate.InputCount];
                gate.CalculateOutput();
            }
            foreach (var output in Outputs)
            {
                output.Value = false;
            }
        }

        public void GenerateTruthTable()
        {
            if (Inputs.Count == 0) return;

            TruthTable.Clear();
            int inputCount = Inputs.Count;
            int totalCombinations = 1 << inputCount;

            for (int i = 0; i < totalCombinations; i++)
            {
                // Установка значений входов
                for (int j = 0; j < inputCount; j++)
                {
                    bool value = ((i >> (inputCount - 1 - j)) & 1) == 1;
                    Inputs[j].Value = value;
                }

                // Принудительно обновляем все вентили
                foreach (var gate in Gates)
                {
                    gate.CalculateOutput();
                }

                // Принудительно обновляем все провода
                UpdateAllWires();

                // Обновляем выходы
                foreach (var output in Outputs)
                {
                    output.Value = false; // сбросим
                }

                // Запускаем симуляцию
                RunSimulation();

                // Собираем данные
                TruthTable.Add(new TruthTableRow
                {
                    InputValues = Inputs.Select(inp => inp.Value).ToArray(),
                    OutputValues = Outputs.Select(o => o.Value).ToArray()
                });
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // =========================== MAIN WINDOW ===========================
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel;
        private bool _isDragging = false;
        private Point _dragStartPoint;
        private object _draggedElement;
        private FrameworkElement _selectedVisual;
        private Path _tempConnectionLine;
        private object _connectionSource;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            DrawGrid();
            WorkCanvas.MouseLeftButtonDown += WorkCanvas_MouseLeftButtonDown;
            WorkCanvas.MouseMove += WorkCanvas_MouseMove;
            WorkCanvas.MouseLeftButtonUp += WorkCanvas_MouseLeftButtonUp;
            WorkCanvas.MouseRightButtonDown += WorkCanvas_MouseRightButtonDown;
        }

        private void DrawGrid()
        {
            const int step = 20;
            const int size = 2000;

            for (int x = 0; x < size; x += step)
            {
                WorkCanvas.Children.Add(new Line
                {
                    X1 = x,
                    Y1 = 0,
                    X2 = x,
                    Y2 = size,
                    Stroke = new SolidColorBrush(Color.FromArgb(30, 180, 175, 170)),
                    StrokeThickness = 0.5
                });
            }

            for (int y = 0; y < size; y += step)
            {
                WorkCanvas.Children.Add(new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = size,
                    Y2 = y,
                    Stroke = new SolidColorBrush(Color.FromArgb(30, 180, 175, 170)),
                    StrokeThickness = 0.5
                });
            }
        }

        private void WorkCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var position = e.GetPosition(WorkCanvas);
            var element = FindElementAt(position);

            if (element != null)
            {
                if (_viewModel.IsConnecting)
                {
                    HandleConnectionClick(element, position);
                }
                else
                {
                    StartDragging(element, position);
                }
                e.Handled = true;
            }
            else
            {
                // При клике на пустое место в режиме соединения - отмена
                if (_viewModel.IsConnecting && _connectionSource != null)
                {
                    HighlightElement(_connectionSource, false);
                    if (_tempConnectionLine != null)
                    {
                        WorkCanvas.Children.Remove(_tempConnectionLine);
                        _tempConnectionLine = null;
                    }
                    _connectionSource = null;
                }
                _viewModel.SelectedGate = null;
                ClearSelection();
            }
        }

        private object FindElementAt(Point position)
        {
            foreach (var child in WorkCanvas.Children)
            {
                if (child is Border border && border.DataContext != null)
                {
                    var left = Canvas.GetLeft(border);
                    var top = Canvas.GetTop(border);
                    if (position.X >= left && position.X <= left + border.ActualWidth &&
                        position.Y >= top && position.Y <= top + border.ActualHeight)
                    {
                        return border.DataContext;
                    }
                }
            }
            return null;
        }

        private void HandleConnectionClick(object element, Point position)
        {
            // Проверяем, можно ли использовать элемент как источник
            bool canBeSource = element is LogicGate || element is InputSource;
            // Проверяем, можно ли использовать элемент как цель
            bool canBeTarget = element is LogicGate || element is OutputDisplay;

            if (_connectionSource == null)
            {
                // Выбираем источник соединения
                if (canBeSource)
                {
                    _connectionSource = element;
                    _viewModel.SetConnectionSource(element);

                    // Визуальная обратная связь - подсветка источника
                    HighlightElement(element, true);

                    _tempConnectionLine = new Path
                    {
                        Stroke = Theme.ConnectionLine,
                        StrokeThickness = 3,
                        StrokeDashArray = new DoubleCollection { 5, 3 },
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                        Tag = "TempWire"
                    };
                    WorkCanvas.Children.Add(_tempConnectionLine);
                }
            }
            else
            {
                // Выбираем цель соединения
                if (canBeTarget && element != _connectionSource)
                {
                    int? inputIndex = null;
                    if (element is LogicGate gate)
                    {
                        var gateTop = gate.Position.Y - 20;
                        var clickY = position.Y;
                        if (gate.InputCount == 1)
                        {
                            inputIndex = 0;
                        }
                        else
                        {
                            // Более точное определение входа по позиции клика
                            var gateCenter = gate.Position.Y;
                            inputIndex = clickY < gateCenter ? 0 : 1;
                        }
                    }

                    _viewModel.CreateConnection(element, inputIndex);
                    UpdateWireVisuals();

                    // Убираем подсветку
                    HighlightElement(_connectionSource, false);
                    HighlightElement(element, false);

                    if (_tempConnectionLine != null)
                    {
                        WorkCanvas.Children.Remove(_tempConnectionLine);
                        _tempConnectionLine = null;
                    }

                    _connectionSource = null;
                    _viewModel.IsConnecting = false;
                }
                else if (element == _connectionSource)
                {
                    // Отмена выбора источника при повторном клике
                    HighlightElement(_connectionSource, false);
                    if (_tempConnectionLine != null)
                    {
                        WorkCanvas.Children.Remove(_tempConnectionLine);
                        _tempConnectionLine = null;
                    }
                    _connectionSource = null;
                }
            }
        }

        private void HighlightElement(object element, bool highlight)
        {
            var visual = FindVisualElement(element);
            if (visual is Border border)
            {
                if (highlight)
                {
                    border.BorderBrush = Theme.ConnectionLine;
                    border.BorderThickness = new Thickness(3);
                }
                else
                {
                    border.BorderBrush = new SolidColorBrush(Theme.BorderColor);
                    border.BorderThickness = new Thickness(2);
                }
            }
        }

        private void StartDragging(object element, Point position)
        {
            _isDragging = true;
            _dragStartPoint = position;
            _draggedElement = element;
            WorkCanvas.CaptureMouse();

            if (element is LogicGate gate)
            {
                _viewModel.SelectedGate = gate;
                SelectVisualElement(FindVisualElement(gate));
            }
        }

        private FrameworkElement FindVisualElement(object dataContext)
        {
            return WorkCanvas.Children.OfType<FrameworkElement>()
                .FirstOrDefault(e => e.DataContext == dataContext);
        }

        private void WorkCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            var position = e.GetPosition(WorkCanvas);

            if (_tempConnectionLine != null && _connectionSource != null)
            {
                var startPoint = GetOutputPoint(_connectionSource);
                _tempConnectionLine.Data = Wire.CreateSmoothGeometry(startPoint, position);
            }

            if (_isDragging && _draggedElement != null)
            {
                var delta = position - _dragStartPoint;

                switch (_draggedElement)
                {
                    case LogicGate gate:
                        gate.Position = new Point(gate.Position.X + delta.X, gate.Position.Y + delta.Y);
                        UpdateGateVisual(gate);
                        break;
                    case InputSource input:
                        input.Position = new Point(input.Position.X + delta.X, input.Position.Y + delta.Y);
                        UpdateInputVisual(input);
                        break;
                    case OutputDisplay output:
                        output.Position = new Point(output.Position.X + delta.X, output.Position.Y + delta.Y);
                        UpdateOutputVisual(output);
                        break;
                }

                _viewModel.UpdateAllWires();
                UpdateWireVisuals();
                _dragStartPoint = position;
            }
        }

        private Point GetOutputPoint(object element)
        {
            return element switch
            {
                LogicGate gate => new Point(gate.Position.X + 30, gate.Position.Y), // Правый край вентиля (ширина 60, центр X, правый край X+30)
                InputSource input => new Point(input.Position.X + 25, input.Position.Y), // Правый край круга (радиус 25)
                _ => new Point()
            };
        }

        private void WorkCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                _draggedElement = null;
                WorkCanvas.ReleaseMouseCapture();
            }
        }

        private void WorkCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var position = e.GetPosition(WorkCanvas);
            var element = FindElementAt(position);

            if (element is LogicGate gate)
            {
                if (MessageBox.Show($"Удалить вентиль {gate.Name}?", "Подтверждение",
                    MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    _viewModel.RemoveGate(gate);
                    RemoveGateVisual(gate);
                    UpdateWireVisuals();
                }
                e.Handled = true;
            }
            else if (element is InputSource input)
            {
                if (MessageBox.Show("Удалить вход?", "Подтверждение",
                    MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    // Удаляем связанные провода из списков элементов
                    var wiresToRemove = _viewModel.Wires.Where(w => w.Source == input).ToList();
                    foreach (var wire in wiresToRemove)
                    {
                        if (wire.Target is LogicGate targetGate)
                            targetGate.InputWires.Remove(wire);
                        else if (wire.Target is OutputDisplay targetOutput)
                            targetOutput.InputWire = null;
                        _viewModel.Wires.Remove(wire);
                    }
                    _viewModel.Inputs.Remove(input);
                    RemoveInputVisual(input);
                    UpdateWireVisuals();
                }
                e.Handled = true;
            }
            else if (element is OutputDisplay output)
            {
                if (MessageBox.Show("Удалить выход?", "Подтверждение",
                    MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    // Удаляем связанные провода из списков элементов
                    var wiresToRemove = _viewModel.Wires.Where(w => w.Target == output).ToList();
                    foreach (var wire in wiresToRemove)
                    {
                        if (wire.Source is LogicGate sourceGate)
                            sourceGate.OutputWires.Remove(wire);
                        else if (wire.Source is InputSource sourceInput)
                            sourceInput.OutputWires.Remove(wire);
                        _viewModel.Wires.Remove(wire);
                    }
                    _viewModel.Outputs.Remove(output);
                    RemoveOutputVisual(output);
                    UpdateWireVisuals();
                }
                e.Handled = true;
            }
        }

        private void SelectVisualElement(FrameworkElement element)
        {
            ClearSelection();
            _selectedVisual = element;
            if (_selectedVisual is Border border)
            {
                border.BorderBrush = Theme.ConnectionLine;
                border.BorderThickness = new Thickness(3);
            }
        }

        private void ClearSelection()
        {
            if (_selectedVisual is Border border)
            {
                border.BorderBrush = new SolidColorBrush(Theme.BorderColor);
                border.BorderThickness = new Thickness(2);
            }
            _selectedVisual = null;
        }

        private void UpdateGateVisual(LogicGate gate)
        {
            if (FindVisualElement(gate) is Border border)
            {
                Canvas.SetLeft(border, gate.Position.X - 30);
                Canvas.SetTop(border, gate.Position.Y - 20);
            }
        }

        private void UpdateInputVisual(InputSource input)
        {
            if (FindVisualElement(input) is Border border)
            {
                Canvas.SetLeft(border, input.Position.X - 25);
                Canvas.SetTop(border, input.Position.Y - 25);
            }
        }

        private void UpdateOutputVisual(OutputDisplay output)
        {
            if (FindVisualElement(output) is Border border)
            {
                Canvas.SetLeft(border, output.Position.X - 30);
                Canvas.SetTop(border, output.Position.Y - 30);
            }
        }

        private void UpdateWireVisuals()
        {
            var wiresToRemove = WorkCanvas.Children.OfType<Path>()
                .Where(path => path != _tempConnectionLine && Equals(path.Tag, "Wire")).ToList();

            foreach (var path in wiresToRemove)
                WorkCanvas.Children.Remove(path);

            foreach (var wire in _viewModel.Wires)
            {
                var path = new Path
                {
                    Stroke = Theme.GateInactive, // Цвет провода всегда тот же что и у вентилей
                    StrokeThickness = 2.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Tag = "Wire"
                };
                wire.VisualPath = path;
                WorkCanvas.Children.Add(path);
            }
        }

        // === UI Handlers ===
        private void AddGate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string tag && Enum.TryParse(tag, out GateType type))
            {
                _viewModel.AddGate(type);
                DrawGateOnCanvas(_viewModel.Gates.Last());
            }
        }

        private void DrawGateOnCanvas(LogicGate gate)
        {
            var border = new Border
            {
                Width = 60,
                Height = 40,
                Background = gate.Color,
                BorderBrush = new SolidColorBrush(Theme.BorderColor),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(5),
                DataContext = gate
            };

            var textBlock = new TextBlock
            {
                Text = gate.DisplayText,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = new SolidColorBrush(Theme.TextColor)
            };

            border.Child = textBlock;

            Canvas.SetLeft(border, gate.Position.X - 30);
            Canvas.SetTop(border, gate.Position.Y - 20);
            WorkCanvas.Children.Add(border);

            gate.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(gate.Color))
                    border.Background = gate.Color;
            };
        }

        private void AddInput_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AddInput();
            DrawInputOnCanvas(_viewModel.Inputs.Last());
        }

        private void DrawInputOnCanvas(InputSource input)
        {
            var nameText = new TextBlock
            {
                Text = input.Name,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Foreground = new SolidColorBrush(Theme.TextColor)
            };

            var border = new Border
            {
                Width = 50,
                Height = 50,
                Background = input.Color,
                BorderBrush = new SolidColorBrush(Theme.BorderColor),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(25),
                DataContext = input,
                Child = nameText,
                Cursor = Cursors.Hand
            };

            Canvas.SetLeft(border, input.Position.X - 25);
            Canvas.SetTop(border, input.Position.Y - 25);
            WorkCanvas.Children.Add(border);

            input.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(input.Color))
                    border.Background = input.Color;
            };
        }

        private void AddOutput_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AddOutput();
            DrawOutputOnCanvas(_viewModel.Outputs.Last());
        }

        private void DrawOutputOnCanvas(OutputDisplay output)
        {
            var nameText = new TextBlock
            {
                Text = output.Name,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Foreground = new SolidColorBrush(Theme.TextColor)
            };

            var border = new Border
            {
                Width = 60,
                Height = 60,
                Background = output.Color,
                BorderBrush = new SolidColorBrush(Theme.BorderColor),
                BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(30),
                DataContext = output,
                Child = nameText
            };

            Canvas.SetLeft(border, output.Position.X - 30);
            Canvas.SetTop(border, output.Position.Y - 30);
            WorkCanvas.Children.Add(border);

            output.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(output.Color))
                    border.Background = output.Color;
            };
        }

        private void StartConnection_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.StartConnectionCommand.Execute(null);
        }

        private void DeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedGate != null)
            {
                var gate = _viewModel.SelectedGate;
                _viewModel.DeleteSelected();
                RemoveGateVisual(gate);
                UpdateWireVisuals(); // Обновляем визуальные провода после удаления
            }
        }

        private void RemoveGateVisual(LogicGate gate)
        {
            var visual = FindVisualElement(gate);
            if (visual != null)
            {
                WorkCanvas.Children.Remove(visual);
            }
            // Удаляем визуальные элементы проводов, связанных с этим вентилем
            var wiresToRemove = WorkCanvas.Children.OfType<Path>()
                .Where(path => path != _tempConnectionLine &&
                       _viewModel.Wires.Any(w => w.VisualPath == path &&
                       (w.Source == gate || w.Target == gate))).ToList();
            foreach (var wirePath in wiresToRemove)
            {
                WorkCanvas.Children.Remove(wirePath);
            }
        }

        private void RemoveInputVisual(InputSource input)
        {
            var visual = FindVisualElement(input);
            if (visual != null)
            {
                WorkCanvas.Children.Remove(visual);
            }
            // Удаляем визуальные элементы проводов
            var wiresToRemove = WorkCanvas.Children.OfType<Path>()
                .Where(path => path != _tempConnectionLine &&
                       _viewModel.Wires.Any(w => w.VisualPath == path && w.Source == input)).ToList();
            foreach (var wirePath in wiresToRemove)
            {
                WorkCanvas.Children.Remove(wirePath);
            }
        }

        private void RemoveOutputVisual(OutputDisplay output)
        {
            var visual = FindVisualElement(output);
            if (visual != null)
            {
                WorkCanvas.Children.Remove(visual);
            }
            // Удаляем визуальные элементы проводов
            var wiresToRemove = WorkCanvas.Children.OfType<Path>()
                .Where(path => path != _tempConnectionLine &&
                       _viewModel.Wires.Any(w => w.VisualPath == path && w.Target == output)).ToList();
            foreach (var wirePath in wiresToRemove)
            {
                WorkCanvas.Children.Remove(wirePath);
            }
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Очистить всю рабочую область?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                _viewModel.ClearAll();
                WorkCanvas.Children.Clear();
                DrawGrid();
            }
        }

        private void RunSimulation_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.RunSimulation();
        }

        private void ResetSimulation_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.ResetSimulation();
        }

        private void GenerateTruthTable_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.GenerateTruthTable();
            UpdateTruthTableColumns();
        }

        private void UpdateTruthTableColumns()
        {
            TruthTableDataGrid.Columns.Clear();

            // Создаем столбцы для входов
            for (int i = 0; i < _viewModel.Inputs.Count; i++)
            {
                var index = i; // Захватываем индекс для замыкания
                var converter = new IndexValueConverter { IsInput = true, Index = index };
                var binding = new Binding
                {
                    Converter = converter
                };

                // Устанавливаем биндинг программно после создания
                var textBlockFactory = new FrameworkElementFactory(typeof(TextBlock));
                textBlockFactory.SetBinding(TextBlock.TextProperty, binding);
                textBlockFactory.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center);
                textBlockFactory.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);

                var dataTemplate = new DataTemplate();
                dataTemplate.VisualTree = textBlockFactory;

                var column = new DataGridTemplateColumn
                {
                    Header = $"Вход {i + 1}",
                    CellTemplate = dataTemplate,
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                };

                TruthTableDataGrid.Columns.Add(column);
            }

            // Создаем столбцы для выходов
            for (int i = 0; i < _viewModel.Outputs.Count; i++)
            {
                var index = i; // Захватываем индекс для замыкания
                var converter = new IndexValueConverter { IsInput = false, Index = index };
                var binding = new Binding
                {
                    Converter = converter
                };

                var textBlockFactory = new FrameworkElementFactory(typeof(TextBlock));
                textBlockFactory.SetBinding(TextBlock.TextProperty, binding);
                textBlockFactory.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center);
                textBlockFactory.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);

                var dataTemplate = new DataTemplate();
                dataTemplate.VisualTree = textBlockFactory;

                var column = new DataGridTemplateColumn
                {
                    Header = $"OUT {i + 1}",
                    CellTemplate = dataTemplate,
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                };

                TruthTableDataGrid.Columns.Add(column);
            }
        }
    }
}