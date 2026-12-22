namespace GameControls
{
    // How far a list has to move until a row is in sight. Up is positive.
    internal static class ListShift
    {
        public static float Find(float rowLow, float rowHigh, float viewLow, float viewHigh)
        {
            if (rowHigh > viewHigh) return viewHigh - rowHigh;
            return rowLow < viewLow ? viewLow - rowLow : 0f;
        }
    }
}
