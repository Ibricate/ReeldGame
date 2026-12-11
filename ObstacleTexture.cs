using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ReeldGame
{
    /// <summary>
    /// Создаёт кисть для препятствий из картинок 16x16 в папке Resources.
    /// Картинка повторяется (тайлится) под размер препятствия.
    /// Порядок поиска: Resources/{levelId}.png, Resources/obstacle.png,
    /// затем Resources/Stone.png. Поддерживаются .png, .jpg, .jpeg, .bmp.
    /// </summary>
    internal static class ObstacleTexture
    {
        private const double TileSize = 16.0;
        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg", ".bmp" };
        private static readonly Dictionary<string, Brush?> Cache = new();

        public static Brush? GetTiledBrush(string levelId)
        {
            lock (Cache)
            {
                if (Cache.TryGetValue(levelId, out Brush? cached))
                {
                    return cached;
                }

                Brush? brush = LoadForLevel(levelId);
                Cache[levelId] = brush;
                return brush;
            }
        }

        private static Brush? LoadForLevel(string levelId)
        {
            foreach (string name in CandidateNames(levelId))
            {
                foreach (string extension in Extensions)
                {
                    Brush? levelBrush = TryLoad($"pack://application:,,,/Resources/Obstacles/{name}{extension}");
                    if (levelBrush is not null)
                    {
                        return levelBrush;
                    }
                }
            }

            foreach (string extension in Extensions)
            {
                Brush? defaultBrush = TryLoad($"pack://application:,,,/Resources/Obstacles/obstacle{extension}");
                if (defaultBrush is not null)
                {
                    return defaultBrush;
                }
            }

            return null;
        }

        private static IEnumerable<string> CandidateNames(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                yield break;
            }

            // Для текущих уровней поддерживаем имена по Id, и короткие имена файлов.
            switch (levelId.ToLowerInvariant())
            {
                case "forest-ambush":
                    yield return "forest-ambush";
                    yield return "ForestAmbush";
                    yield return "Forest";
                    break;

                case "stone-cave":
                    yield return "stone-cave";
                    yield return "StoneCave";
                    yield return "Stone";
                    break;

                case "ruined-castle":
                    yield return "ruined-castle";
                    yield return "RuinedCastle";
                    yield return "Castle";
                    break;

                default:
                    yield return levelId;
                    break;
            }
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
                    TileMode = TileMode.Tile,
                    Viewport = new Rect(0, 0, TileSize, TileSize),
                    ViewportUnits = BrushMappingMode.Absolute,
                    AlignmentX = AlignmentX.Left,
                    AlignmentY = AlignmentY.Top,
                    Stretch = Stretch.Fill
                };

                brush.Freeze();
                return brush;
            }
            catch
            {
                // Картинки может не быть - тогда используется цветной фон.
                return null;
            }
        }
    }
}
