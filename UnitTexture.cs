using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ReeldGame
{
    /// <summary>
    /// Загружает спрайты юнитов 16x16 из папки Resources/Units.
    /// Спрайт растягивается под размер юнита на арене.
    /// Игрок: {characterId}.png (например, knight.png).
    /// Враг: enemy-{levelId}.png, затем {levelId}.png, затем enemy.png.
    /// Поддерживаются .png, .jpg, .jpeg, .bmp.
    /// </summary>
    internal static class UnitTexture
    {
        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg", ".bmp" };
        private static readonly Dictionary<string, Brush?> Cache = new();

        public static Brush? GetPlayerBrush(string characterId) => GetBrush(characterId);

        public static ImageSource? GetPlayerImage(string characterId) =>
            GetPlayerBrush(characterId) is ImageBrush brush ? brush.ImageSource : null;

        public static Brush? GetEnemyBrush(string levelId)
        {
            if (!string.IsNullOrWhiteSpace(levelId))
            {
                Brush? levelBrush = GetBrush($"enemy-{levelId}", levelId);
                if (levelBrush is not null)
                {
                    return levelBrush;
                }
            }

            return GetBrush("enemy");
        }

        private static Brush? GetBrush(params string[] names)
        {
            lock (Cache)
            {
                string key = string.Join("|", names);
                if (Cache.TryGetValue(key, out Brush? cached))
                {
                    return cached;
                }

                Brush? brush = Load(names);
                Cache[key] = brush;
                return brush;
            }
        }

        private static Brush? Load(IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                foreach (string extension in Extensions)
                {
                    Brush? brush = TryLoad($"pack://application:,,,/Resources/Units/{name}{extension}");
                    if (brush is not null)
                    {
                        return brush;
                    }
                }
            }

            return null;
        }

        private static Brush? TryLoad(string uri)
        {
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri(uri, UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                image.Freeze();

                var brush = new ImageBrush(image)
                {
                    Stretch = Stretch.Uniform,
                    AlignmentX = AlignmentX.Center,
                    AlignmentY = AlignmentY.Center
                };

                brush.Freeze();
                return brush;
            }
            catch
            {
                // Спрайта может не быть — тогда остаётся цветная заливка.
                return null;
            }
        }
    }
}
