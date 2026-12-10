using System;

namespace ServiceCore.Helpers
{
    public static class CairoTime
    {
        private static readonly TimeZoneInfo CairoTimeZone;

        static CairoTime()
        {
            try
            {
                // Windows timezone ID for Egypt
                CairoTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                // Fallback for Linux/macOS
                try
                {
                    CairoTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
                }
                catch (TimeZoneNotFoundException)
                {
                    // Ultimate fallback if neither is found (UTC+2)
                    CairoTimeZone = TimeZoneInfo.CreateCustomTimeZone("CairoFallback", new TimeSpan(2, 0, 0), "Cairo Fallback", "Cairo Fallback");
                }
            }
        }

        public static DateTime Now
        {
            get
            {
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, CairoTimeZone);
            }
        }

        public static DateTime FromUtc(DateTime utcDateTime)
        {
            var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, CairoTimeZone);
        }
    }
}

