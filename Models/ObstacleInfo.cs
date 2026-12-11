using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReeldGame.Models
{
    public sealed class ObstacleInfo
    {
        public double X { get; init; }      // 0..1 — доля ширины арены
        public double Y { get; init; }      // 0..1 — доля высоты арены
        public double Width { get; init; }  // 0..1
        public double Height { get; init; } // 0..1
    }
}