using System;

namespace ImageProcessingApp.Filters
{
    /// <summary>
    /// Интерфейс для фильтров обработки изображений.
    /// Обеспечивает потокобезопасную обработку построчно.
    /// </summary>
    public interface IImageFilter
    {
        /// <summary>
        /// Название фильтра для отображения в интерфейсе.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Обрабатывает одну строку изображения в буфере байт.
        /// </summary>
        /// <param name="srcBytes">Исходный массив байт изображения (формат BGRA, 4 байта на пиксель).</param>
        /// <param name="dstBytes">Результирующий массив байт изображения (формат BGRA, 4 байта на пиксель).</param>
        /// <param name="y">Индекс обрабатываемой строки (координата Y).</param>
        /// <param name="width">Ширина изображения в пикселях.</param>
        /// <param name="stride">Ширина строки в байтах (включая выравнивание).</param>
        void ProcessRow(byte[] srcBytes, byte[] dstBytes, int y, int width, int stride);
    }
}
