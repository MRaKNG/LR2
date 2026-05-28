using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ImageProcessingApp.Filters;
using ImageProcessingApp.Services;

namespace ImageProcessingApp
{
    public partial class MainForm : Form
    {
        private readonly ImageProcessor _processor = new ImageProcessor();
        private Bitmap? _originalImage = null;
        private CancellationTokenSource? _cts = null;

        // UI Элементы управления
        private Panel? _sidebar;
        private Panel? _mainContent;
        private PictureBox? _picImage;
        
        private ComboBox? _cmbMode;
        private TrackBar? _trackThreads;
        private Label? _lblThreadsValue;
        
        private Button? _btnLoad;
        private Button? _btnGenerate;
        private Button? _btnRun;
        private Button? _btnCancel;
        private ProgressBar? _progressBar;

        public MainForm()
        {
            InitializeComponent();
            SetupEvents();
            SetUiState(processing: false);
        }

        private void InitializeComponent()
        {
            // Настройка главного окна
            this.Text = "Инверсия цветов изображения (Вариант 1) - Лабораторная работа №2";
            this.Size = new Size(1000, 700);
            this.MinimumSize = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(20, 20, 26);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            // 1. Боковая панель управления (Sidebar)
            _sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 280,
                BackColor = Color.FromArgb(30, 30, 40),
                Padding = new Padding(15)
            };

            // 2. Основная рабочая область (Main Content)
            _mainContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 20, 26),
                Padding = new Padding(10)
            };

            // Добавляем панели на форму
            this.Controls.Add(_mainContent);
            this.Controls.Add(_sidebar);

            BuildSidebarControls();
            BuildMainContentControls();
        }

        private void BuildSidebarControls()
        {
            if (_sidebar == null) return;

            int currentY = 15;
            int controlWidth = _sidebar.Width - 30;

            // Заголовок Управления
            Label lblHeader = new Label
            {
                Text = "УПРАВЛЕНИЕ ИЗОБРАЖЕНИЕМ",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(0, 168, 204),
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 25),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _sidebar.Controls.Add(lblHeader);
            currentY += 30;

            // Кнопка загрузки
            _btnLoad = new Button
            {
                Text = "Открыть файл",
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 168, 204),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnLoad.FlatAppearance.BorderSize = 0;
            _sidebar.Controls.Add(_btnLoad);
            currentY += 44;

            // Кнопка генерации теста
            _btnGenerate = new Button
            {
                Text = "Сгенерировать тест (4000x4000)",
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 45, 58),
                ForeColor = Color.LightGray,
                Cursor = Cursors.Hand
            };
            _btnGenerate.FlatAppearance.BorderSize = 0;
            _sidebar.Controls.Add(_btnGenerate);
            currentY += 55;

            // Разделитель Многопоточности
            Label lblMultithread = new Label
            {
                Text = "МНОГОПОТОЧНОСТЬ (TPL)",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(0, 168, 204),
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 25),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _sidebar.Controls.Add(lblMultithread);
            currentY += 30;

            // Режим параллельности
            Label lblMode = new Label
            {
                Text = "Метод параллельной обработки:",
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 20),
                ForeColor = Color.LightGray
            };
            _sidebar.Controls.Add(lblMode);
            currentY += 22;

            _cmbMode = new ComboBox
            {
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(45, 45, 58),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cmbMode.Items.Add("Задачи (Task.Run)");
            _cmbMode.Items.Add("Параллельный цикл (Parallel.For)");
            _cmbMode.SelectedIndex = 0;
            _sidebar.Controls.Add(_cmbMode);
            currentY += 35;

            // Количество потоков
            Label lblThreads = new Label
            {
                Text = "Количество задач / потоков:",
                Location = new Point(15, currentY),
                Size = new Size(controlWidth - 60, 20),
                ForeColor = Color.LightGray
            };
            _sidebar.Controls.Add(lblThreads);

            _lblThreadsValue = new Label
            {
                Text = Environment.ProcessorCount.ToString(),
                Location = new Point(15 + controlWidth - 50, currentY),
                Size = new Size(40, 20),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(0, 168, 204),
                TextAlign = ContentAlignment.MiddleRight
            };
            _sidebar.Controls.Add(_lblThreadsValue);
            currentY += 22;

            _trackThreads = new TrackBar
            {
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 45),
                Minimum = 1,
                Maximum = Math.Max(32, Environment.ProcessorCount * 2),
                Value = Environment.ProcessorCount,
                TickStyle = TickStyle.None,
                BackColor = Color.FromArgb(30, 30, 40)
            };
            _sidebar.Controls.Add(_trackThreads);
            currentY += 55;

            // Кнопка запуска
            _btnRun = new Button
            {
                Text = "Запустить инверсию",
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point),
                Cursor = Cursors.Hand
            };
            _btnRun.FlatAppearance.BorderSize = 0;
            _sidebar.Controls.Add(_btnRun);
            currentY += 44;

            // Кнопка отмены
            _btnCancel = new Button
            {
                Text = "Отменить обработку",
                Location = new Point(15, currentY),
                Size = new Size(controlWidth, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(235, 87, 87),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnCancel.FlatAppearance.BorderSize = 0;
            _sidebar.Controls.Add(_btnCancel);
        }

        private void BuildMainContentControls()
        {
            if (_mainContent == null) return;

            // Прогресс бар вверху основной рабочей области
            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 6,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };
            _mainContent.Controls.Add(_progressBar);

            // Область для отображения изображения
            Panel pnlImageHolder = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(25, 25, 33),
                Padding = new Padding(10)
            };
            _mainContent.Controls.Add(pnlImageHolder);

            _picImage = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(20, 20, 26)
            };
            pnlImageHolder.Controls.Add(_picImage);

            // Выводим пустой прогресс-бар поверх изображения с отступом
            pnlImageHolder.Controls.SetChildIndex(_picImage, 0);
        }

        private void SetupEvents()
        {
            // Изменение числа потоков
            if (_trackThreads != null && _lblThreadsValue != null)
            {
                _trackThreads.ValueChanged += (s, e) =>
                {
                    _lblThreadsValue.Text = _trackThreads.Value.ToString();
                };
            }

            // Настройка кнопок
            if (_btnLoad != null) _btnLoad.Click += BtnLoad_Click;
            if (_btnGenerate != null) _btnGenerate.Click += BtnGenerate_Click;
            if (_btnRun != null) _btnRun.Click += BtnRun_Click;
            if (_btnCancel != null) _btnCancel.Click += BtnCancel_Click;
        }

        private void SetUiState(bool processing)
        {
            if (_btnLoad != null) _btnLoad.Enabled = !processing;
            if (_btnGenerate != null) _btnGenerate.Enabled = !processing;
            if (_btnRun != null) _btnRun.Enabled = !processing;
            if (_btnCancel != null) _btnCancel.Enabled = processing;
            
            if (_cmbMode != null) _cmbMode.Enabled = !processing;
            if (_trackThreads != null) _trackThreads.Enabled = !processing;
        }

        private void BtnLoad_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*";
                ofd.Title = "Выберите исходное изображение";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    LoadImageFromFile(ofd.FileName);
                }
            }
        }

        private async void BtnGenerate_Click(object? sender, EventArgs e)
        {
            SetUiState(processing: true);
            if (_progressBar != null)
            {
                _progressBar.Style = ProgressBarStyle.Marquee;
            }

            try
            {
                // Генерируем тестовую картинку в фоне
                Bitmap generated = await Task.Run(() => GenerateLargePattern());
                
                _originalImage?.Dispose();
                _originalImage = generated;

                if (_picImage != null) _picImage.Image = _originalImage;

                MessageBox.Show("Тестовое изображение 4000x4000 успешно сгенерировано!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при генерации изображения: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (_progressBar != null)
                {
                    _progressBar.Style = ProgressBarStyle.Continuous;
                    _progressBar.Value = 0;
                }
                SetUiState(processing: false);
            }
        }

        private async void BtnRun_Click(object? sender, EventArgs e)
        {
            if (_originalImage == null)
            {
                MessageBox.Show("Пожалуйста, сначала откройте файл изображения или сгенерируйте тест.", "Предупреждение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _cts = new CancellationTokenSource();
            SetUiState(processing: true);

            if (_progressBar != null) _progressBar.Value = 0;

            IImageFilter filter = new ColorInversionFilter();
            int threadCount = _trackThreads?.Value ?? Environment.ProcessorCount;
            bool useParallelFor = _cmbMode?.SelectedIndex == 1;

            try
            {
                var progress = new Progress<int>(percent =>
                {
                    if (_progressBar != null) _progressBar.Value = percent;
                });

                // Запуск параллельной обработки
                ImageProcessor.ProcessingResult result;
                if (useParallelFor)
                {
                    result = await Task.Run(() => 
                        _processor.ProcessParallelFor(_originalImage, filter, threadCount, progress, _cts.Token)
                    );
                }
                else
                {
                    result = await Task.Run(() => 
                        _processor.ProcessParallelTasks(_originalImage, filter, threadCount, progress, _cts.Token)
                    );
                }

                // Отображаем полученный результат и перезаписываем оригинал
                var oldOriginal = _originalImage;
                _originalImage = result.ProcessedImage;
                oldOriginal?.Dispose();

                if (_picImage != null) _picImage.Image = _originalImage;

                MessageBox.Show(
                    $"Инверсия цветов успешно выполнена!\n" +
                    $"Метод: {result.ModeName}\n" +
                    $"Потоков/задач: {result.ThreadCount}\n" +
                    $"Время обработки: {result.ElapsedMilliseconds} мс", 
                    "Успех", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Обработка была прервана пользователем.", "Отмена", MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (_progressBar != null) _progressBar.Value = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при расчёте: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                SetUiState(processing: false);
            }
        }

        private void BtnCancel_Click(object? sender, EventArgs e)
        {
            _cts?.Cancel();
        }

        private void LoadImageFromFile(string path)
        {
            try
            {
                using (var tempImg = Image.FromFile(path))
                {
                    _originalImage?.Dispose();
                    
                    // Конвертируем в 32-битный ARGB формат для быстрой обработки
                    _originalImage = new Bitmap(tempImg.Width, tempImg.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(_originalImage))
                    {
                        g.DrawImage(tempImg, 0, 0, tempImg.Width, tempImg.Height);
                    }
                }

                if (_picImage != null) _picImage.Image = _originalImage;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить изображение: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Bitmap GenerateLargePattern()
        {
            int size = 4000;
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            int bytes = data.Stride * data.Height;
            byte[] arr = new byte[bytes];
            
            // Используем Parallel.For для быстрой генерации градиентного паттерна
            Parallel.For(0, size, y =>
            {
                int rowStart = y * data.Stride;
                for (int x = 0; x < size; x++)
                {
                    int idx = rowStart + x * 4;
                    
                    double cx = (double)x / size * Math.PI * 6;
                    double cy = (double)y / size * Math.PI * 6;
                    
                    byte r = (byte)(127 + 127 * Math.Sin(cx));
                    byte g = (byte)(127 + 127 * Math.Cos(cy));
                    byte b = (byte)(127 + 127 * Math.Sin(cx + cy));
                    
                    arr[idx + 0] = b; // Blue
                    arr[idx + 1] = g; // Green
                    arr[idx + 2] = r; // Red
                    arr[idx + 3] = 255; // Alpha
                }
            });
            
            Marshal.Copy(arr, 0, data.Scan0, bytes);
            bmp.UnlockBits(data);
            return bmp;
        }
    }
}
