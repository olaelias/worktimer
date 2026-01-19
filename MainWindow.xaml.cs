using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using WorkTimer.Models;
using WorkTimer.Services;

namespace WorkTimer
{
    public partial class MainWindow : Window
    {
        private DateTime _currentDay = DateTime.Today;

        private readonly TimerStorageService _storage;
        private WorkTimerData _data;
        private string _currentFilePath = string.Empty;

        private readonly DispatcherTimer _tickTimer;
        private readonly DispatcherTimer _autosaveTimer;

        private bool _isRunning = false;
        private DateTime _lastTickTime;

        public MainWindow()
        {
            InitializeComponent();

            _storage = new TimerStorageService();

            // Ladda senaste timer eller skapa ny
            var latest = _storage.GetLatestTimerFile();
            if (latest != null)
            {
                try
                {
                    _data = _storage.Load(latest);
                    _currentFilePath = latest;

                    // Kontrollera om senaste sparade dag är idag, annars nollställ
                    var lastSavedDay = _data.Days
                        .OrderByDescending(d => d.Date)
                        .FirstOrDefault()?.Date.Date;

                    if (lastSavedDay != DateTime.Today)
                    {
                        // Skapa ny dag och nollställ dagens tid
                        _data.GetOrCreateDay(DateTime.Today).TotalSeconds = 0;
                    }

                }
                catch
                {
                    _data = new WorkTimerData();
                    _currentFilePath = _storage.CreateNewTimerFile();
                }
            }
            else
            {
                _data = new WorkTimerData();
                _currentFilePath = _storage.CreateNewTimerFile();
            }

            _tickTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _tickTimer.Tick += TickTimer_Tick;

            _autosaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(10)
            };
            _autosaveTimer.Tick += AutosaveTimer_Tick;
            _autosaveTimer.Start();

            UpdateTodayDisplay();
            BuildMonthGrid();
        }

        private void TickTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isRunning) return;

            var now = DateTime.Now;

            // Kontrollera om dagen har bytts
            if (now.Date != _currentDay)
            {
                // Ny dag → nollställ dagens tid
                _currentDay = now.Date;

                // Se till att en ny dag skapas i datamodellen
                _data.GetOrCreateDay(_currentDay);

                // Uppdatera UI
                UpdateTodayDisplay();
                BuildMonthGrid();
            }

            // Normal tick-beräkning
            var delta = now - _lastTickTime;
            _lastTickTime = now;

            var seconds = (int)Math.Round(delta.TotalSeconds);
            if (seconds < 0) seconds = 0;
            if (seconds > 5) seconds = 1; // skydd mot hopp

            _data.AddSecondsToToday(seconds);

            UpdateTodayDisplay();
            UpdateMonthGridColors();
        }


        private void AutosaveTimer_Tick(object? sender, EventArgs e)
        {
            SaveCurrent();
        }

        private void UpdateTodayDisplay()
        {
            var seconds = _data.GetSecondsForDate(DateTime.Today);
            var ts = TimeSpan.FromSeconds(seconds);
            TodayTimeText.Text = $"{(int)ts.TotalHours:00}:{ts.Minutes:00}";
        }

        private void BuildMonthGrid()
        {
            MonthGrid.Children.Clear();

            var today = DateTime.Today;
            var startDate = today.AddDays(-29); // 30 dagar inkl idag

            for (int i = 0; i < 30; i++)
            {
                var date = startDate.AddDays(i);
                var border = new Border
                {
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(0.5),
                    Margin = new Thickness(2),
                    Padding = new Thickness(4)
                };

                var stack = new StackPanel();

                var dateText = new TextBlock
                {
                    Text = date.ToString("dd/MM"),
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                var hours = _data.GetSecondsForDate(date) / 3600.0;
                var hoursText = new TextBlock
                {
                    Text = hours > 0 ? $"{hours:0.0} h" : "",
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                if (hours > 0)
                {
                    border.Background = new SolidColorBrush(Color.FromRgb(180, 230, 180));
                }
                else
                {
                    border.Background = Brushes.White;
                }

                stack.Children.Add(dateText);
                stack.Children.Add(hoursText);
                border.Child = stack;

                MonthGrid.Children.Add(border);
            }
        }

        private void UpdateMonthGridColors()
        {
            var today = DateTime.Today;
            var startDate = today.AddDays(-29);

            for (int i = 0; i < MonthGrid.Children.Count; i++)
            {
                if (MonthGrid.Children[i] is not Border border) continue;
                if (border.Child is not StackPanel stack) continue;

                var date = startDate.AddDays(i);
                var hours = _data.GetSecondsForDate(date) / 3600.0;

                var hoursText = stack.Children.OfType<TextBlock>().Skip(1).FirstOrDefault();
                if (hoursText != null)
                {
                    hoursText.Text = hours > 0 ? $"{hours:0.0} h" : "";
                }

                if (hours > 0)
                {
                    border.Background = new SolidColorBrush(Color.FromRgb(180, 230, 180));
                }
                else
                {
                    border.Background = Brushes.White;
                }
            }
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {// Om datumet bytts sedan senaste stopp → nollställ dagens timer
            if (DateTime.Today != _currentDay)
            {
                _currentDay = DateTime.Today;
                _data.GetOrCreateDay(_currentDay).TotalSeconds = 0;
                UpdateTodayDisplay();
                BuildMonthGrid();
            }

            if (_isRunning) return;
            _isRunning = true;
            UpdateIndicator();

            _lastTickTime = DateTime.Now;
            _tickTimer.Start();
            SaveCurrent(); // spara vid start
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning) return;
            _isRunning = false;
            UpdateIndicator();

            _tickTimer.Stop();
            SaveCurrent(); // spara vid stopp
        }

        private void SaveCurrent()
        {
            if (string.IsNullOrEmpty(_currentFilePath)) return;
            try
            {
                _storage.Save(_currentFilePath, _data);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kunde inte spara timerfilen:\n{ex.Message}", "Fel vid sparning",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NewTimer_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning)
            {
                MessageBox.Show("Stoppa timern innan du skapar en ny.", "Information",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _data = new WorkTimerData();
            _currentFilePath = _storage.CreateNewTimerFile();
            UpdateTodayDisplay();
            BuildMonthGrid();
        }

        private void OpenTimer_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning)
            {
                MessageBox.Show("Stoppa timern innan du öppnar en annan timer.", "Information",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new OpenFileDialog
            {
                InitialDirectory = _storage.TimersFolder,
                Filter = "Timerfiler (*.json)|*.json|Alla filer (*.*)|*.*"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var data = _storage.Load(dlg.FileName);
                    _data = data;
                    _currentFilePath = dlg.FileName;
                    UpdateTodayDisplay();
                    BuildMonthGrid();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Kunde inte öppna timerfilen:\n{ex.Message}", "Fel",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportTimer_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                InitialDirectory = _storage.TimersFolder,
                Filter = "Timerfiler (*.json)|*.json|Alla filer (*.*)|*.*",
                FileName = System.IO.Path.GetFileName(_currentFilePath)
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _storage.Save(dlg.FileName, _data);
                    _currentFilePath = dlg.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Kunde inte exportera timerfilen:\n{ex.Message}", "Fel",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrent();
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            SaveCurrent();
            base.OnClosed(e);
        }

        private void UpdateIndicator()
        {
            if (_isRunning)
                TimerIndicator.Fill = new SolidColorBrush(Color.FromRgb(0, 200, 0)); // grön
            else
                TimerIndicator.Fill = new SolidColorBrush(Color.FromRgb(200, 0, 0)); // röd
        }

    }
}
