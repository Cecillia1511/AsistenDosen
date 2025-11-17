using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.Helpers
{
    public static class ValidationHelper
    {
        public static bool IsValidUntarEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            // Format: nama.nim@stu.untar.ac.id
            var regex = new Regex(@"^[a-z0-9]+\.\d{9}@stu\.untar\.ac\.id$", RegexOptions.IgnoreCase);
            return regex.IsMatch(email);
        }
    }
}
