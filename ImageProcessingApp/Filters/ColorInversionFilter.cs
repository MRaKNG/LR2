using System;

namespace ImageProcessingApp.Filters
{
    /// <summary>
    /// Фильтр инверсии цветов (Вариант 1).
    /// Вычитает значения всех цветовых компонентов (R, G, B) из 255.
    /// </summary>
    public class ColorInversionFilter : IImageFilter
    {
        public string Name => "Инверсия цветов (Вариант 1)";

        public void ProcessRow(byte[] srcBytes, byte[] dstBytes, int y, int width, int stride)
        {
            int rowOffset = y * stride;
            for (int x = 0; x < width; x++)
            {
                int pixelOffset = rowOffset + x * 4;

                // В Windows и GDI+ пиксели хранятся в формате BGRA (Blue, Green, Red, Alpha)
                byte b = srcBytes[pixelOffset + 0];
                byte g = srcBytes[pixelOffset + 1];
                byte r = srcBytes[pixelOffset + 2];
                byte a = srcBytes[pixelOffset + 3];

                // Полная инверсия всех каналов
                dstBytes[pixelOffset + 0] = (byte)(255 - b);
                dstBytes[pixelOffset + 1] = (byte)(255 - g);
                dstBytes[pixelOffset + 2] = (byte)(255 - r);
                dstBytes[pixelOffset + 3] = a; // Альфа-канал сохраняем без изменений
            }
        }
    }
}
