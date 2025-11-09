using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WpfApp3773
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        private int _counter = 0;
        private readonly object _lock = new object();

        private readonly Queue<int> _queue = new Queue<int>();
        private bool _isRunning = true;
        private readonly List<string> _messages = new List<string>();
        private Dispatcher _dispatcher;

        public MainWindow()
        {
            InitializeComponent();
            _dispatcher = Dispatcher.CurrentDispatcher;
            this.Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _isRunning = false;
        }

        private void LogMessage(string message)
        {
            _dispatcher.Invoke(() =>
            {
                _messages.Add(message);
                OutputTextBox.Text = string.Join(Environment.NewLine, _messages);
                OutputTextBox.ScrollToEnd();
            });
        }

        private async void StartRaceCondition_Click(object sender, RoutedEventArgs e)
        {
            _counter = 0;
            _messages.Clear();
            LogMessage("Запущена гонка данных...");

            await Task.Run(() =>
            {
                Parallel.For(0, 1000, i =>
                {
                    int temp = _counter;
                    Thread.Sleep(1);
                    _counter = temp + 1;
                    LogMessage($"Гонка: Поток {Thread.CurrentThread.ManagedThreadId}, Counter = {_counter}");
                });
                LogMessage($"Гонка: Финальное значение Counter = {_counter}");
            });
        }

        private async void StartSafeAdd_Click(object sender, RoutedEventArgs e)
        {
            _counter = 0;
            _messages.Clear();
            LogMessage("Запущено безопасное добавление...");

            await Task.Run(() =>
            {
                Parallel.For(0, 1000, i =>
                {
                    lock (_lock)
                    {
                        int temp = _counter;
                        Thread.Sleep(1);
                        _counter = temp + 1;
                        LogMessage($"Безопасно: Поток {Thread.CurrentThread.ManagedThreadId}, Counter = {_counter}");
                    }
                });
                LogMessage($"Безопасно: Финальное значение Counter = {_counter}");
            });
        }

        private void CheckMonitorTimeout_Click(object sender, RoutedEventArgs e)
        {
            LogMessage("Попытка входа в монитор с таймаутом...");
            if (Monitor.TryEnter(_lock, TimeSpan.FromMilliseconds(100)))
            {
                try
                {
                    LogMessage("Монитор захвачен.  Выполняется критическая секция...");
                    Thread.Sleep(1000);
                }
                finally
                {
                    Monitor.Exit(_lock);
                    LogMessage("Монитор освобожден.");
                }
            }
            else
            {
                LogMessage("Не удалось захватить монитор за отведенное время.");
            }
        }

        private async Task Producer()
        {
            int item = 0;
            while (_isRunning)
            {
                lock (_lock)
                {
                    _queue.Enqueue(item++);
                    LogMessage($"Производитель: Добавлен элемент {item - 1}. Всего элементов: {_queue.Count}");
                    Monitor.Pulse(_lock);
                }
                await Task.Delay(500);
            }
            LogMessage("Производитель завершил работу.");
        }

        private async Task Consumer()
        {
            while (_isRunning)
            {
                lock (_lock)
                {
                    while (_queue.Count == 0 && _isRunning)
                    {
                        LogMessage("Потребитель: Очередь пуста, ожидание...");
                        Monitor.Wait(_lock);
                    }

                    if (!_isRunning) break;

                    int item = _queue.Dequeue();
                    LogMessage($"Потребитель: Обработан элемент {item}.  Осталось элементов: {_queue.Count}");
                }
                await Task.Delay(1000);
            }
            LogMessage("Потребитель завершил работу.");
        }

        private void StartProducerConsumer_Click(object sender, RoutedEventArgs e)
        {
            _messages.Clear();
            LogMessage("Запущен Производитель-Потребитель...");
            Task.Run(() => Producer());
            Task.Run(() => Consumer());
        }
    }
}