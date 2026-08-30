using System.Drawing;

namespace JusungLevel.Classes
{
    public class DisplayRect
    {
        public Rectangle SystemTime
        {
            get
            {
                // Left, Top, Right, Bottom
                return RectHelper.FromLTRB(750, RectHelper.ShiftForNewBackground(28), 1000, RectHelper.ShiftForNewBackground(43));
            }
        }
    }

}
