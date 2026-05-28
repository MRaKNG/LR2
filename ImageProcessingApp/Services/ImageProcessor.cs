using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using ImageProcessingApp.Filters;

namespace ImageProcessingApp.Services
{
    /// <summary>
    /// Сервис для обработки изображений в однопоточном и многопоточном режимах.
    /// </summary>
    public class ImageProcessor
    {
        /// <summary>
        /// Результат обработки изображения с метриками производительности.
        /// </summary>
        public class ProcessingResult
        {
            public Bitmap ProcessedImage { get; }
            public long ElapsedMilliseconds { get; }
            public int ThreadCount { get; }
            public string ModeName { get; }

            public ProcessingResult(Bitmap processedImage, long elapsedMilliseconds, int threadCount, string modeName)
            {
                ProcessedImage = processedImage;
                ElapsedMilliseconds = elapsedMilliseconds;
                ThreadCount = threadCount;
                ModeName = modeName;
            }
        }

        /// <summary>
        /// Обработка в последовательном (однопоточном) режиме.
        /// </summary>
        public ProcessingResult ProcessSequential(Bitmap srcBitmap, IImageFilter filter, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            int width = srcBitmap.Width;
            int height = srcBitmap.Height;

            // Блокируем исходное изображение в памяти
            BitmapData srcData = srcBitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            int bytesCount = srcData.Stride * srcData.Height;
            byte[] srcBytes = new byte[bytesCount];
            byte[] dstBytes = new byte[bytesCount];

            // Копируем пиксели в массив байт
            Marshal.Copy(srcData.Scan0, srcBytes, 0, bytesCount);
            srcBitmap.UnlockBits(srcData);

            int stride = srcData.Stride;

            // Обрабатываем построчно в одном потоке
            for (int y = 0; y < height; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                filter.ProcessRow(srcBytes, dstBytes, y, width, stride);

                // Обновляем прогресс (не чаще чем на каждый 1% выполнения для оптимизации UI)
                if (progress != null && (y % Math.Max(1, height / 100) == 0 || y == height - 1))
                {
                    int percent = (int)((double)(y + 1) / height * 100);
                    progress.Report(percent);
                }
            }

            // Создаем новое изображение из результирующего массива байт
            Bitmap dstBitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData dstData = dstBitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            Marshal.Copy(dstBytes, 0, dstData.Scan0, bytesCount);
            dstBitmap.UnlockBits(dstData);

            stopwatch.Stop();
            return new ProcessingResult(dstBitmap, stopwatch.ElapsedMilliseconds, 1, "Последовательный");
        }

        /// <summary>
        /// Обработка с использованием массива задач (Task[]) с ручным разделением работы (многопоточный режим).
        /// </summary>
        public ProcessingResult ProcessParallelTasks(Bitmap srcBitmap, IImageFilter filter, int numberOfTasks, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            int width = srcBitmap.Width;
            int height = srcBitmap.Height;

            BitmapData srcData = srcBitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            int bytesCount = srcData.Stride * srcData.Height;
            byte[] srcBytes = new byte[bytesCount];
            byte[] dstBytes = new byte[bytesCount];

            Marshal.Copy(srcData.Scan0, srcBytes, 0, bytesCount);
            srcBitmap.UnlockBits(srcData);

            int stride = srcData.Stride;
            int processedRows = 0;

            // Определяем количество строк на одну задачу
            int rowsPerTask = height / numberOfTasks;
            int remainingRows = height % numberOfTasks;

            Task[] tasks = new Task[numberOfTasks];
            int currentRow = 0;

            for (int i = 0; i < numberOfTasks; i++)
            {
                int taskRows = rowsPerTask + (i < remainingRows ? 1 : 0);
                if (taskRows == 0) continue;

                int startRow = currentRow;
                int endRow = startRow + taskRows;
                currentRow = endRow;

                // Запускаем задачу на обработку выделенного диапазона строк
                tasks[i] = Task.Run(() =>
                {
                    for (int y = startRow; y < endRow; y++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        filter.ProcessRow(srcBytes, dstBytes, y, width, stride);

                        // Безопасное инкрементирование счетчика обработанных строк
                        int currentProcessed = Interlocked.Increment(ref processedRows);

                        // Сообщаем прогресс раз в 1%
                        if (progress != null && (currentProcessed % Math.Max(1, height / 100) == 0 || currentProcessed == height))
                        {
                            int percent = (int)((double)currentProcessed / height * 100);
                            progress.Report(percent);
                        }
                    }
                }, cancellationToken);
            }

            // Ожидаем завершения всех задач
            try
            {
                Task.WaitAll(tasks);
            }
            catch (AggregateException ae)
            {
                // Если была отмена, пробрасываем OperationCanceledException
                ae.Handle(x => x is OperationCanceledException);
                throw new OperationCanceledException(cancellationToken);
            }

            Bitmap dstBitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData dstData = dstBitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            Marshal.Copy(dstBytes, 0, dstData.Scan0, bytesCount);
            dstBitmap.UnlockBits(dstData);

            stopwatch.Stop();
            return new ProcessingResult(dstBitmap, stopwatch.ElapsedMilliseconds, numberOfTasks, "Task.Run");
        }

        /// <summary>
        /// Обработка с использованием Parallel.For (TPL параллельный цикл).
        /// </summary>
        public ProcessingResult ProcessParallelFor(Bitmap srcBitmap, IImageFilter filter, int maxDegreeOfParallelism, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            int width = srcBitmap.Width;
            int height = srcBitmap.Height;

            BitmapData srcData = srcBitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            int bytesCount = srcData.Stride * srcData.Height;
            byte[] srcBytes = new byte[bytesCount];
            byte[] dstBytes = new byte[bytesCount];

            Marshal.Copy(srcData.Scan0, srcBytes, 0, bytesCount);
            srcBitmap.UnlockBits(srcData);

            int stride = srcData.Stride;
            int processedRows = 0;

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism,
                CancellationToken = cancellationToken
            };

            try
            {
                Parallel.For(0, height, parallelOptions, y =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    filter.ProcessRow(srcBytes, dstBytes, y, width, stride);

                    int currentProcessed = Interlocked.Increment(ref processedRows);

                    if (progress != null && (currentProcessed % Math.Max(1, height / 100) == 0 || currentProcessed == height))
                    {
                        int percent = (int)((double)currentProcessed / height * 100);
                        progress.Report(percent);
                    }
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }

            Bitmap dstBitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData dstData = dstBitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            Marshal.Copy(dstBytes, 0, dstData.Scan0, bytesCount);
            dstBitmap.UnlockBits(dstData);

            stopwatch.Stop();
            return new ProcessingResult(dstBitmap, stopwatch.ElapsedMilliseconds, maxDegreeOfParallelism, "Parallel.For");
        }
    }
}
