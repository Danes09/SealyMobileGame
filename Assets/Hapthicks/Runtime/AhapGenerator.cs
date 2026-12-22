// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using System.Collections.Generic;
using System.Text;
using System.Globalization;

/// <summary>
/// Holds parameters for classifying haptic transients (peaks) on iOS.
/// </summary>

namespace Hapthicks
{
    public class IOSTransientFilter
    {
        public float PEAK_I { get; private set; }    // Minimum intensity to consider a peak
        public float VALLEY_I { get; private set; }  // Maximum intensity for neighbors to be a valley
        public float SHARP_HI { get; private set; }  // Minimum sharpness for a transient peak

        public IOSTransientFilter(float peakI, float valleyI, float sharpHi)
        {
            PEAK_I = peakI;
            VALLEY_I = valleyI;
            SHARP_HI = sharpHi;
        }
    }

    /// <summary>
    /// Utility for generating AHAP (Apple Haptic) JSON strings from curve data.
    /// </summary>
    public class AhapGenerator
    {
        /// <summary>
        /// Identifies "peaks" in the intensity/sharpness envelopes to be encoded as haptic transients.
        /// </summary>
        /// <param name="t">List of time points (seconds)</param>
        /// <param name="i">List of intensity values (0-1)</param>
        /// <param name="sh">List of sharpness values (0-1)</param>
        /// <param name="filter">Peak/valley filter, or null for defaults</param>
        /// <returns>List of indices that are transient peaks</returns>
        public static List<int> ClassifyPeaks(List<float> t,
                                              List<float> i,
                                              List<float> sh,
                                              IOSTransientFilter filter)
        {
            // Use default filter if none provided
            filter ??= new IOSTransientFilter(0.35f, 0.25f, 0.8f);

            List<int> transientIdx = new();

            // Detect isolated intensity or sharpness peaks between valleys
            for (int idx = 1; idx < t.Count - 1; idx++)
            {
                // Neighboring values are low ("valleys")
                bool isolated =
                    i[idx - 1] < filter.VALLEY_I && i[idx + 1] < filter.VALLEY_I;

                // Current value is high in intensity or sharpness
                bool high = i[idx] >= filter.PEAK_I || sh[idx] >= filter.SHARP_HI;

                // If both conditions met, mark as transient peak
                if (isolated && high)
                    transientIdx.Add(idx);
            }

            return transientIdx;
        }

        /// <summary>
        /// Generates an AHAP JSON string for the continuous portion of a haptic effect (excluding transients).
        /// </summary>
        /// <param name="t">Time points</param>
        /// <param name="i">Intensity values</param>
        /// <param name="sh">Sharpness values</param>
        /// <param name="transientIdx">Indices to skip (these are handled as transients)</param>
        /// <returns>AHAP JSON string for the continuous pattern</returns>
        public static string BuildContinuousAHAP(
            List<float> t, List<float> i, List<float> sh, List<int> transientIdx)
        {
            string ahapContinuous = "";

            // Build lists for only the continuous (non-transient) part of the curve
            var cTime = new List<float>();
            var cInt = new List<float>();
            var cSha = new List<float>();

            for (int idx = 0; idx < t.Count; idx++)
            {
                if (transientIdx.Contains(idx)) continue;      // skip peaks
                cTime.Add(t[idx]);
                cInt.Add(i[idx]);
                cSha.Add(sh[idx]);
            }

            // If there's nothing left, return an empty result
            if (cTime.Count == 0) { return ahapContinuous; }

            float total = cTime[^1]; // Duration of the continuous segment
            var sb = new StringBuilder(2048);
            sb.Append("{\"Version\":1.0,\"Pattern\":[");

            // Add baseline continuous event
            sb.Append("{\"Event\":{");
            sb.Append("\"EventType\":\"HapticContinuous\",\"Time\":0,");
            sb.AppendFormat(CultureInfo.InvariantCulture,
                            "\"EventDuration\":{0},", total);
            sb.Append("\"EventParameters\":[");
            sb.Append("{\"ParameterID\":\"HapticIntensity\",\"ParameterValue\":1.0},");
            sb.AppendFormat(CultureInfo.InvariantCulture,
                            "{{\"ParameterID\":\"HapticSharpness\",\"ParameterValue\":{0}}}",
                            cSha[0]);
            sb.Append("]}},"); // close event

            // Append parameter curves for intensity and sharpness
            AppendCurve(sb, "HapticIntensityControl", cTime, cInt);
            sb.Append(',');
            AppendCurve(sb, "HapticSharpnessControl", cTime, cSha);

            sb.Append("]}");
            ahapContinuous = sb.ToString();

            return ahapContinuous;
        }

        /// <summary>
        /// Generates an AHAP JSON string for the transient "peaks" of a haptic effect.
        /// </summary>
        /// <param name="t">Time points</param>
        /// <param name="i">Intensity values</param>
        /// <param name="sh">Sharpness values</param>
        /// <param name="transientIdx">Indices to encode as transients</param>
        /// <returns>AHAP JSON string for transient events</returns>
        public static string BuildTransientAHAP(
            List<float> t, List<float> i, List<float> sh, List<int> transientIdx)
        {
            string ahapTransient = "";

            // If there are no peaks, return empty string
            if (transientIdx.Count == 0) { return ahapTransient; }

            var sb = new StringBuilder(1024);
            sb.Append("{\"Version\":1.0,\"Pattern\":[");

            // Add each transient event (one per peak)
            for (int k = 0; k < transientIdx.Count; k++)
            {
                int idx = transientIdx[k];
                sb.Append("{\"Event\":{");
                sb.Append("\"EventType\":\"HapticTransient\",");
                sb.AppendFormat(CultureInfo.InvariantCulture,
                                "\"Time\":{0},", t[idx]);
                sb.Append("\"EventParameters\":[");
                sb.AppendFormat(CultureInfo.InvariantCulture,
                                "{{\"ParameterID\":\"HapticIntensity\",\"ParameterValue\":{0}}},",
                                i[idx]);
                sb.AppendFormat(CultureInfo.InvariantCulture,
                                "{{\"ParameterID\":\"HapticSharpness\",\"ParameterValue\":{0}}}",
                                sh[idx]);
                sb.Append("]}}");
                if (k < transientIdx.Count - 1) sb.Append(',');
            }
            sb.Append("]}");
            ahapTransient = sb.ToString();

            return ahapTransient;
        }

        /// <summary>
        /// Appends a parameter curve (intensity or sharpness) to the AHAP JSON.
        /// </summary>
        /// <param name="sb">StringBuilder used to construct JSON</param>
        /// <param name="pid">ParameterID, e.g., "HapticIntensityControl"</param>
        /// <param name="tm">Time values</param>
        /// <param name="val">Parameter values (intensity or sharpness)</param>
        private static void AppendCurve(StringBuilder sb, string pid,
                                        IList<float> tm, IList<float> val)
        {
            sb.Append("{\"ParameterCurve\":{");
            sb.AppendFormat("\"ParameterID\":\"{0}\",\"Time\":0,", pid);
            sb.Append("\"ParameterCurveControlPoints\":[");
            for (int j = 0; j < tm.Count; j++)
            {
                sb.Append('{');
                sb.AppendFormat(CultureInfo.InvariantCulture,
                                "\"Time\":{0},\"ParameterValue\":{1}",
                                tm[j], val[j]);
                sb.Append('}');
                if (j < tm.Count - 1) sb.Append(',');
            }
            sb.Append("]}}");
        }
    }
}