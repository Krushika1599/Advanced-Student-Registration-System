using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Web;
using System.Web.Hosting;

namespace StudentRegistrationSystem.Helpers
{
    /// <summary>
    /// Handles all outgoing SMTP email: OTP verification emails and admin notification emails.
    /// Templates are loaded from ~/EmailTemplates/*.html and placeholders are replaced.
    /// </summary>
    public static class EmailHelper
    {
        #region Configuration

        private static string SmtpHost => ConfigurationManager.AppSettings["SmtpHost"];
        private static int SmtpPort => Convert.ToInt32(ConfigurationManager.AppSettings["SmtpPort"]);
        private static bool SmtpSsl => Convert.ToBoolean(ConfigurationManager.AppSettings["SmtpEnableSsl"]);
        private static string SmtpUser => ConfigurationManager.AppSettings["SmtpUserName"];
        private static string SmtpPass => ConfigurationManager.AppSettings["SmtpPassword"];
        private static string FromName => ConfigurationManager.AppSettings["SmtpFromName"];
        private static string AdminEmail => ConfigurationManager.AppSettings["AdminEmail"];

        #endregion

        #region Core Send

        private static bool SendEmail(string toEmail, string subject, string htmlBody, out string errorDetail, string attachmentPath = null)
        {
            errorDetail = null;
            try
            {
                using (MailMessage mail = new MailMessage())
                {
                    mail.From = new MailAddress(SmtpUser, FromName);
                    mail.To.Add(toEmail);
                    mail.Subject = subject;
                    mail.Body = htmlBody;
                    mail.IsBodyHtml = true;

                    if (!string.IsNullOrEmpty(attachmentPath) && File.Exists(attachmentPath))
                    {
                        mail.Attachments.Add(new Attachment(attachmentPath));
                    }

                    using (SmtpClient client = new SmtpClient(SmtpHost, SmtpPort))
                    {
                        client.EnableSsl = SmtpSsl;
                        client.Credentials = new NetworkCredential(SmtpUser, SmtpPass);
                        // Default SmtpClient timeout is 100 seconds - if the network blocks
                        // outbound port 587 (common on corporate/campus networks) the button
                        // appears to "do nothing" for a very long time before ever failing.
                        // Fail fast instead so the UI can show a real error quickly.
                        client.Timeout = 15000; // 15 seconds
                        client.Send(mail);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                // Log the error - never let email failure crash registration
                System.Diagnostics.Trace.TraceError("EmailHelper.SendEmail error: " + ex.Message);
                errorDetail = ex.Message;
                return false;
            }
        }

        #endregion

        #region Template Loading

        private static string LoadTemplate(string templateFileName)
        {
            try
            {
                string path = HostingEnvironment.MapPath("~/EmailTemplates/" + templateFileName);
                if (File.Exists(path))
                    return File.ReadAllText(path);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("EmailHelper.LoadTemplate error: " + ex.Message);
            }
            return string.Empty;
        }

        #endregion

        #region OTP Email

        public static bool SendOtpEmail(string toEmail, string studentName, string otp, int expiryMinutes, out string errorDetail)
        {
            string body = LoadTemplate("StudentOTP.html");

            if (string.IsNullOrEmpty(body))
            {
                // Fallback inline template if file missing
                body = "<h2>Hello " + studentName + "</h2><p>Your OTP is <b>" + otp + "</b>. It expires in " + expiryMinutes + " minutes.</p>";
            }
            else
            {
                body = body.Replace("{{StudentName}}", studentName)
                           .Replace("{{OTP}}", otp)
                           .Replace("{{ExpiryMinutes}}", expiryMinutes.ToString())
                           .Replace("{{Year}}", DateTime.Now.Year.ToString());
            }

            return SendEmail(toEmail, "Your Email Verification OTP", body, out errorDetail);
        }

        // Backward-compatible overload (no error detail) for any other existing callers.
        public static bool SendOtpEmail(string toEmail, string studentName, string otp, int expiryMinutes)
        {
            string ignored;
            return SendOtpEmail(toEmail, studentName, otp, expiryMinutes, out ignored);
        }

        #endregion

        #region Admin Notification Email

        public static bool SendAdminNotification(string studentName, string studentId, string email,
            string country, DateTime registrationDate, string photoAbsolutePath)
        {
            string body = LoadTemplate("AdminNotification.html");

            if (string.IsNullOrEmpty(body))
            {
                body = "<h2>New Registration</h2><p>" + studentName + " (" + studentId + ") - " + email + " - " + country + "</p>";
            }
            else
            {
                body = body.Replace("{{StudentName}}", studentName)
                           .Replace("{{StudentID}}", studentId)
                           .Replace("{{Email}}", email)
                           .Replace("{{Country}}", country)
                           .Replace("{{RegistrationDate}}", registrationDate.ToString("dd MMM yyyy, hh:mm tt"))
                           .Replace("{{Year}}", DateTime.Now.Year.ToString());
            }

            string adminErrorIgnored;
            return SendEmail(AdminEmail, "New Student Registration - " + studentId, body, out adminErrorIgnored, photoAbsolutePath);
        }

        #endregion
    }
}