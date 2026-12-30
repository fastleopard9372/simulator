using System;
using System.Globalization;
using UnityEngine;

namespace UAVSimulator.Core
{
    // Turns scene positions into latitude and longitude. The launch pad has the coordinates entered in the menu;
    // +Z is north and +X is east. Doubles are used because a float is only exact to about half a metre here.
    public sealed class GeoReference
    {
        public readonly double MetresPerLatitude, MetresPerLongitude;
        private readonly double padLatitude, padLongitude;
        private readonly Vector3 pad;

        public GeoReference(double latitude, double longitude, Vector3 padPosition)
        {
            padLatitude = latitude;
            padLongitude = longitude;
            pad = padPosition;
            double angle = latitude * Math.PI / 180.0;
            // Length of one degree on the WGS84 ellipsoid.
            MetresPerLatitude = 111132.92 - 559.82 * Math.Cos(2.0 * angle) + 1.175 * Math.Cos(4.0 * angle) - 0.0023 * Math.Cos(6.0 * angle);
            // A degree of longitude shrinks to nothing at the poles; one metre keeps the division safe.
            MetresPerLongitude = Math.Max(1.0, 111412.84 * Math.Cos(angle) - 93.5 * Math.Cos(3.0 * angle) + 0.118 * Math.Cos(5.0 * angle));
        }

        public double Latitude(float z) { return Math.Max(-90.0, Math.Min(90.0, padLatitude + (z - pad.z) / MetresPerLatitude)); }

        // Not wrapped at 180 degrees, so map grid lines stay in order. Use Wrap before showing it.
        public double Longitude(float x) { return padLongitude + (x - pad.x) / MetresPerLongitude; }

        public float North(double latitude) { return pad.z + (float)((latitude - padLatitude) * MetresPerLatitude); }
        public float East(double longitude) { return pad.x + (float)((longitude - padLongitude) * MetresPerLongitude); }

        public static double Wrap(double longitude)
        {
            double value = (longitude + 180.0) % 360.0;
            return (value < 0.0 ? value + 360.0 : value) - 180.0;
        }

        // Smallest 1, 2 or 5 step (such as 0.0005 degrees) that is not less than the given number of degrees.
        public static double GridStep(double degrees)
        {
            double power = Math.Pow(10.0, Math.Floor(Math.Log10(degrees)));
            double ratio = degrees / power;
            return power * (ratio <= 1.0 ? 1.0 : ratio <= 2.0 ? 2.0 : ratio <= 5.0 ? 5.0 : 10.0);
        }

        // Accepts a decimal point or comma. limit is 90 for latitude and 180 for longitude.
        public static bool TryParse(string text, double limit, out double value)
        {
            value = 0.0;
            if (string.IsNullOrEmpty(text)) return false;
            return double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                value >= -limit && value <= limit;
        }

        public static string Format(double value, int decimals) { return value.ToString("F" + decimals, CultureInfo.InvariantCulture); }
        public static string LatitudeText(double value) { return Side(value, " N", " S"); }
        public static string LongitudeText(double value) { return Side(Wrap(value), " E", " W"); }

        // Six decimals are about 0.1 m. Values that round to zero count as north or east.
        private static string Side(double value, string positive, string negative)
        {
            return Format(Math.Abs(value), 6) + (value < -0.0000005 ? negative : positive);
        }
    }
}
