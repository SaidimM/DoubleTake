using System;
using Windows.ApplicationModel;
using Windows.System.UserProfile;

namespace QuickTranslator
{
    public static class PackageIdentityHelper
    {
        private static bool? _isPackaged;

        public static bool IsPackaged()
        {
            if (_isPackaged.HasValue)
                return _isPackaged.Value;

            try
            {
                _ = Package.Current.Id;
                _isPackaged = true;
            }
            catch
            {
                _isPackaged = false;
            }

            return _isPackaged.Value;
        }

        public static string DetectDefaultCloudRegion()
        {
            try
            {
                string homeRegion = GlobalizationPreferences.HomeGeographicRegion;
                if (string.Equals(homeRegion, "CN", StringComparison.OrdinalIgnoreCase))
                    return "cn";
            }
            catch { }

            return "global";
        }
    }
}
