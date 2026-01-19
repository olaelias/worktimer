using System;
using System.Collections.Generic;
using System.Linq;

namespace WorkTimer.Models
{
    public class WorkTimerData
    {
        public List<WorkDayEntry> Days { get; set; } = new();
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public WorkDayEntry GetOrCreateDay(DateTime date)
        {
            date = date.Date;
            var day = Days.FirstOrDefault(d => d.Date.Date == date);
            if (day == null)
            {
                day = new WorkDayEntry { Date = date, TotalSeconds = 0 };
                Days.Add(day);
            }
            return day;
        }

        public int GetSecondsForDate(DateTime date)
        {
            date = date.Date;
            return Days.FirstOrDefault(d => d.Date.Date == date)?.TotalSeconds ?? 0;
        }

        public void AddSecondsToToday(int seconds)
        {
            var day = GetOrCreateDay(DateTime.Today);
            day.TotalSeconds += seconds;
        }
    }
}
