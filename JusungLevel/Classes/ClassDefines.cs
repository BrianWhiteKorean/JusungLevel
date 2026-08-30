using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JusungLevel.Classes
{
    internal class ClassDefines
    {
    }

    public enum SensorType
    {
        Baumer,
        Simulator
    }

    public static class GlobalSettings
    {
        public static SensorType SensorType { get; set; } = SensorType.Baumer;      // 디폴트 값
    }

    // 1. 개별 포인트 데이터 구조
    public class PointData
    {
        public string Name { get; set; }
        public double Value { get; set; } // mm 단위 실수 데이터

        public PointData(string name, double value)
        {
            Name = name;
            Value = value;
        }
    }
}
