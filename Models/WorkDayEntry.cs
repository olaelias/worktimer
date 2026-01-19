using System;

namespace WorkTimer.Models
{
    public class WorkDayEntry
    {
        public DateTime Date { get; set; }
        public int TotalSeconds { get; set; }

        public double TotalHours => TotalSeconds / 3600.0;
    }
}
