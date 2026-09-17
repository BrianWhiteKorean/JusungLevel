using System.Drawing;

namespace JusungLevel_V2.Classes
{
    public static class RectHelper
    {
        private const int NewBackgroundYOffset = -9;

        public static Rectangle FromLTRB(int left, int top, int right, int bottom)
        {
            return new Rectangle(left, top, right - left, bottom - top);
        }

        public static int ShiftForNewBackground(int y)
        {
            return y + NewBackgroundYOffset;
        }
    }
}




