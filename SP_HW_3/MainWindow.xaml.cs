using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace SP_HW_3
{
    public partial class MainWindow : Window
    {
        private long[] _numbers;
        private long[] _multiThreadResult;
        private long[] _singleThreadResult; 
        private readonly object _lockObject = new object();
        private const int MaxArraySize = 100;
        private const long MaxValue = 1_000_000_000; 
        private int _overflowCount = 0;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void GenerateBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Random rand = new Random();
                int size = rand.Next(10, MaxArraySize + 1);
                _numbers = new long[size];

                for (int i = 0; i < size; i++)
                {
                    _numbers[i] = rand.Next(1, (int)Math.Min(MaxValue, int.MaxValue));
                }

                DisplayArray(_numbers, "Исходный массив");
                _multiThreadResult = null;
                _singleThreadResult = null;
                ResultMultiThread.Text = "-";
                StatsMultiThread.Text = "Время выполнения: -";
                ThreadCountInfo.Text = $"Размер массива: {size} элементов";
                OverflowInfo.Text = "Переполнений: -";
                ComparisonResult.Text = "Нажмите Сравнить с однопоточным для проверки";
                ComparisonResult.Foreground = System.Windows.Media.Brushes.Gray;

                MessageBox.Show($"Сгенерирован массив из {size} элементов", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при генерации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProcessBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_numbers == null || _numbers.Length == 0)
            {
                MessageBox.Show("Сначала сгенерируйте массив", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _overflowCount = 0;

                Stopwatch stopwatch = Stopwatch.StartNew();

                _multiThreadResult = new long[_numbers.Length];

                int processorCount = Environment.ProcessorCount;
                int threadCount = Math.Min(processorCount * 2, _numbers.Length);

                if (_numbers.Length < 10)
                {
                    threadCount = Math.Min(2, _numbers.Length);
                }

                int chunkSize = (int)Math.Ceiling((double)_numbers.Length / threadCount);
                List<Thread> threads = new List<Thread>();

                for (int t = 0; t < threadCount; t++)
                {
                    int startIndex = t * chunkSize;
                    int endIndex = Math.Min(startIndex + chunkSize, _numbers.Length);

                    if (startIndex >= _numbers.Length) break;

                    Thread thread = new Thread(() =>
                    {
                        ProcessArrayChunk(startIndex, endIndex, _numbers, _multiThreadResult);
                    });

                    thread.Name = $"Thread-{t + 1}";
                    threads.Add(thread);
                    thread.Start();
                }

                foreach (Thread thread in threads)
                {
                    thread.Join();
                }

                stopwatch.Stop();

                DisplayArray(_multiThreadResult, "Результат");
                StatsMultiThread.Text = $"Время выполнения: {stopwatch.ElapsedMilliseconds} ";
                ThreadCountInfo.Text = $"Потоков: {threads.Count}, элементов: {_numbers.Length}";
                OverflowInfo.Text = $"Переполнений: {_overflowCount}";

                MessageBox.Show($"Многопоточная обработка завершена\n" +
                               $"Время: {stopwatch.ElapsedMilliseconds} \n" +
                               $"Использовано потоков: {threads.Count}\n" +
                               $"Переполнений: {_overflowCount}",
                               "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при многопоточной обработке: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProcessArrayChunk(int startIndex, int endIndex, long[] source, long[] destination)
        {
            try
            {
                for (int i = startIndex; i < endIndex; i++)
                {
                    long number = source[i];

                    if (number <= 0)
                    {
                        destination[i] = 0;
                        continue;
                    }

                    try
                    {
                        checked
                        {
                            long result = number * number;
                            destination[i] = result;
                        }
                    }
                    catch (OverflowException)
                    {
                        destination[i] = long.MaxValue;

                        Interlocked.Increment(ref _overflowCount);

                        Debug.WriteLine($"Переполнение: {number}^2 не помещается в long");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка в потоке: {ex.Message}");
            }
        }

        private void CompareBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_multiThreadResult == null)
            {
                MessageBox.Show("Сначала выполните многопоточную обработку", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _singleThreadResult = new long[_numbers.Length];
                int singleOverflowCount = 0;

                for (int i = 0; i < _numbers.Length; i++)
                {
                    long number = _numbers[i];

                    if (number <= 0)
                    {
                        _singleThreadResult[i] = 0;
                        continue;
                    }

                    try
                    {
                        checked
                        {
                            _singleThreadResult[i] = number * number;
                        }
                    }
                    catch (OverflowException)
                    {
                        _singleThreadResult[i] = long.MaxValue;
                        singleOverflowCount++;
                    }
                }

                bool isIdentical = true;
                int mismatchCount = 0;
                for (int i = 0; i < _multiThreadResult.Length; i++)
                {
                    if (_multiThreadResult[i] != _singleThreadResult[i])
                    {
                        isIdentical = false;
                        mismatchCount++;
                        if (mismatchCount <= 5) 
                        {
                            Debug.WriteLine($"Несовпадение {i}: " +
                                          $"многопоточный={_multiThreadResult[i]}, " +
                                          $"однопоточный={_singleThreadResult[i]}");
                        }
                    }
                }

                if (isIdentical)
                {
                    ComparisonResult.Text = $"Результаты совпадают. " +
                                           $"Переполнений: {singleOverflowCount}";
                    ComparisonResult.Foreground = System.Windows.Media.Brushes.Green;
                }
                else
                {
                    ComparisonResult.Text = $"ОБНАРУЖЕНЫ РАЗЛИЧИЯ. Несовпадений: {mismatchCount} из {_multiThreadResult.Length}";
                    ComparisonResult.Foreground = System.Windows.Media.Brushes.Red;

                    MessageBox.Show($"Обнаружены различия между многопоточным и однопоточным результатами\n" +
                                   $"Несовпадений: {mismatchCount} из {_multiThreadResult.Length}\n" +
                                   $"Проверить.",
                                   "Ошибка сравнения", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сравнении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DisplayArray(long[] array, string title)
        {
            try
            {
                if (array == null || array.Length == 0)
                {
                    ArrayInfo.Text = $"{title}: массив пуст";
                    return;
                }

                int displayCount = Math.Min(50, array.Length);
                string elements = string.Join(", ", array.Take(displayCount).Select(x => x.ToString()));

                int overflowCount = array.Count(x => x == long.MaxValue);
                string overflowInfo = overflowCount > 0 ?
                    $"\nОбнаружено переполнений: {overflowCount}" :
                    "";

                string result = $"{title} [{array.Length} элементов]:\n" +
                               $"{elements}" +
                               (array.Length > 50 ? $" ... и еще {array.Length - 50} элементов" : "") +
                               overflowInfo;

                if (title.Contains("многопоточный"))
                {
                    ResultMultiThread.Text = result;
                }
                else
                {
                    ArrayInfo.Text = result;
                }
            }
            catch (Exception ex)
            {
                ArrayInfo.Text = $"Ошибка отображения: {ex.Message}";
            }
        }

        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            _numbers = null;
            _multiThreadResult = null;
            _singleThreadResult = null;
            _overflowCount = 0;
            ArrayInfo.Text = "Массив не создан";
            ResultMultiThread.Text = "-";
            StatsMultiThread.Text = "Время выполнения: -";
            ThreadCountInfo.Text = "Размер массива: -";
            OverflowInfo.Text = "Переполнений: -";
            ComparisonResult.Text = "Нажмите Сравнить с однопоточным для проверки";
            ComparisonResult.Foreground = System.Windows.Media.Brushes.Gray;

            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}