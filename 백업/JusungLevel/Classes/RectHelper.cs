using System.Drawing;

namespace JusungLevel.Classes
{
    public static class RectHelper
    {
        public static Rectangle FromLTRB(int left, int top, int right, int bottom)
        {
            return new Rectangle(left, top, right - left, bottom - top);
        }
    }
}
