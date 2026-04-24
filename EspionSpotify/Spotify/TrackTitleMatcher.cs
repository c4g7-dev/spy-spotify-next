using System;
using System.Text.RegularExpressions;
using EspionSpotify.Enums;
using EspionSpotify.Models;

namespace EspionSpotify.Spotify
{
    /// <summary>
    /// Evaluates whether a <see cref="Track"/> matches the user-defined
    /// title expression (plain substring, wildcard or regex) and, in regex
    /// / wildcard mode, extracts a "group key" (first capture group) that
    /// the <see cref="Watcher"/> uses to merge consecutive matching tracks
    /// into a single continuous recording.
    /// </summary>
    public static class TrackTitleMatcher
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

        public static bool IsMatch(Track track, UserSettings settings)
        {
            return TryMatch(track, settings, out _, out _);
        }

        public static bool TryMatch(Track track, UserSettings settings, out string groupKey)
        {
            return TryMatch(track, settings, out groupKey, out _);
        }

        public static bool TryMatch(Track track, UserSettings settings,
            out string groupKey, out string cleanedTitle)
        {
            groupKey = null;
            cleanedTitle = null;
            if (track == null || settings == null) return true;
            if (settings.TitleMatchMode == TitleMatchMode.None) return true;
            if (string.IsNullOrWhiteSpace(settings.TitleMatchExpression)) return true;

            var haystack = BuildHaystack(track, settings.TitleMatchIncludeArtist);
            if (string.IsNullOrEmpty(haystack)) return !settings.TitleMatchInvert;

            bool matched;
            try
            {
                switch (settings.TitleMatchMode)
                {
                    case TitleMatchMode.Contains:
                        matched = haystack.IndexOf(settings.TitleMatchExpression,
                            StringComparison.OrdinalIgnoreCase) >= 0;
                        break;
                    case TitleMatchMode.Wildcard:
                    {
                        var m = Regex.Match(haystack, WildcardToRegex(settings.TitleMatchExpression),
                            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
                        matched = m.Success;
                        if (matched)
                        {
                            groupKey = ExtractGroupKey(m, settings);
                            cleanedTitle = ExtractCleanedTitle(m);
                        }
                        break;
                    }
                    case TitleMatchMode.Regex:
                    {
                        var m = Regex.Match(haystack, settings.TitleMatchExpression,
                            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
                        matched = m.Success;
                        if (matched)
                        {
                            groupKey = ExtractGroupKey(m, settings);
                            cleanedTitle = ExtractCleanedTitle(m);
                        }
                        break;
                    }
                    default:
                        return true;
                }
            }
            catch (ArgumentException)
            {
                // Invalid user-provided regex: fall through and allow recording so we
                // never silently block everything because of a typo.
                return true;
            }
            catch (RegexMatchTimeoutException)
            {
                return true;
            }

            if (matched && settings.TitleMatchGroupByCapture && !string.IsNullOrEmpty(groupKey)
                && !IsInRange(groupKey, settings))
            {
                matched = false;
                groupKey = null;
                cleanedTitle = null;
            }

            if (settings.TitleMatchInvert)
            {
                matched = !matched;
                if (!matched)
                {
                    groupKey = null;
                    cleanedTitle = null;
                }
            }

            return matched;
        }

        private static string BuildHaystack(Track track, bool includeArtist)
        {
            var title = track.Title ?? string.Empty;
            var ext = track.TitleExtended ?? string.Empty;
            if (!string.IsNullOrEmpty(ext))
            {
                title = string.IsNullOrEmpty(title) ? ext : title + " - " + ext;
            }

            if (!includeArtist) return title;

            var artist = track.Artist ?? string.Empty;
            if (string.IsNullOrEmpty(artist)) return title;
            if (string.IsNullOrEmpty(title)) return artist;
            return artist + " - " + title;
        }

        private static string WildcardToRegex(string pattern)
        {
            return "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
        }

        private static string ExtractGroupKey(Match m, UserSettings settings)
        {
            if (!settings.TitleMatchGroupByCapture) return null;
            if (m.Groups.Count >= 2 && m.Groups[1].Success)
            {
                // Normalize whitespace inside the key so "100 B" and "100  B" merge.
                var key = Regex.Replace(m.Groups[1].Value.Trim(), @"\s+", " ");

                // Normalize the leading number: strip any extra leading zeros but
                // keep the common 3-digit padding so "26" -> "026", "0026" -> "026",
                // "026" -> "026", "100 B" -> "100 B".  That way episodes that are
                // released with inconsistent padding (e.g. "0026" between "025" and
                // "027") merge correctly and use one single canonical filename.
                var lead = Regex.Match(key, @"^(\d+)(.*)$");
                if (lead.Success && int.TryParse(lead.Groups[1].Value, out var n))
                {
                    var digits = lead.Groups[1].Value.Length;
                    var pad = digits >= 3 ? 3 : digits; // don't upscale single/double digits
                    key = n.ToString(new string('0', pad)) + lead.Groups[2].Value;
                }
                return key;
            }
            return m.Value;
        }

        private static string ExtractCleanedTitle(Match m)
        {
            if (m.Groups.Count >= 3 && m.Groups[2].Success)
            {
                return m.Groups[2].Value.Trim();
            }
            return null;
        }

        private static bool IsInRange(string groupKey, UserSettings settings)
        {
            if (settings.TitleMatchNumberMin == null && settings.TitleMatchNumberMax == null) return true;
            // Extract leading number (handles "100 B" -> 100).
            var numMatch = Regex.Match(groupKey ?? string.Empty, @"^\d+");
            if (!numMatch.Success || !int.TryParse(numMatch.Value, out var n)) return true;
            if (settings.TitleMatchNumberMin != null && n < settings.TitleMatchNumberMin.Value) return false;
            if (settings.TitleMatchNumberMax != null && n > settings.TitleMatchNumberMax.Value) return false;
            return true;
        }
    }
}
