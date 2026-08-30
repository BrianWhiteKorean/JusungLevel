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
                return RectHelper.FromLTRB(1160, RectHelper.ShiftForNewBackground(12), 1350, RectHelper.ShiftForNewBackground(40));
            }
        }
    }

}
