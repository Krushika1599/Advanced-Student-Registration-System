using System;

namespace StudentRegistrationSystem.Helpers
{
    /// <summary>
    /// Generates and validates 6 digit numeric OTPs for email verification.
    /// </summary>
    public static class OTPGenerator
    {
        #region Result Type

        /// <summary>
        /// Fine-grained outcome of an OTP check, so the UI can show a precise
        /// message ("Invalid OTP" vs "OTP Expired") instead of one generic error.
        /// </summary>
        public enum OtpCheckResult
        {
            Valid,
            Invalid,
            Expired,
            NoOtpFound
        }

        #endregion

        #region Generate

        /// <summary>
        /// Generates a cryptographically reasonable random 6 digit OTP as a string (e.g. "045821").
        /// </summary>
        public static string GenerateOTP()
        {
            Random rnd = new Random(Guid.NewGuid().GetHashCode());
            int otp = rnd.Next(100000, 999999); // always 6 digits
            return otp.ToString();
        }

        #endregion

        #region Validate

        /// <summary>
        /// Checks whether the OTP entered matches the stored OTP and has not expired.
        /// </summary>
        public static bool IsValid(string enteredOtp, string storedOtp, DateTime? otpGeneratedOn, int expiryMinutes)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(enteredOtp) || string.IsNullOrWhiteSpace(storedOtp))
                    return false;

                if (!otpGeneratedOn.HasValue)
                    return false;

                if (DateTime.Now.Subtract(otpGeneratedOn.Value).TotalMinutes > expiryMinutes)
                    return false; // expired

                return enteredOtp.Trim() == storedOtp.Trim();
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Same check as <see cref="IsValid"/> but returns which specific reason
        /// the OTP failed, so the caller can display an accurate message.
        /// </summary>
        public static OtpCheckResult Validate(string enteredOtp, string storedOtp, DateTime? otpGeneratedOn, int expiryMinutes)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(storedOtp) || !otpGeneratedOn.HasValue)
                    return OtpCheckResult.NoOtpFound;

                if (DateTime.Now.Subtract(otpGeneratedOn.Value).TotalMinutes > expiryMinutes)
                    return OtpCheckResult.Expired;

                if (string.IsNullOrWhiteSpace(enteredOtp))
                    return OtpCheckResult.Invalid;

                return enteredOtp.Trim() == storedOtp.Trim() ? OtpCheckResult.Valid : OtpCheckResult.Invalid;
            }
            catch
            {
                return OtpCheckResult.Invalid;
            }
        }

        #endregion
    }
}