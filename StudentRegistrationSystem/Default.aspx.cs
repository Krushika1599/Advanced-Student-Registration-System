using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Web.UI;
using System.Web.UI.WebControls;
using StudentRegistrationSystem.Helpers;

namespace StudentRegistrationSystem
{
    public partial class Default : Page
    {
        #region Fields

        private string ConnStr => ConfigurationManager.ConnectionStrings["StudentRegistrationDB"].ConnectionString;
        private int OtpExpiryMinutes => Convert.ToInt32(ConfigurationManager.AppSettings["OtpExpiryMinutes"]);

        #endregion

        #region Page Load

        protected void Page_Load(object sender, EventArgs e)
        {
            try
            {
                if (!IsPostBack)
                {
                    int editId;
                    if (int.TryParse(Request.QueryString["editId"], out editId))
                    {
                        if (!LoadStudentForEdit(editId))
                        {
                            ShowMessage("Student record not found. Starting a new registration instead.", "warning");
                            txtStudentID.Text = StudentIdGenerator.GenerateStudentId();
                        }
                    }
                    else
                    {
                        txtStudentID.Text = StudentIdGenerator.GenerateStudentId();
                    }

                    LoadDashboardStats();
                    txtDOB.Attributes["max"] = DateTime.Now.AddYears(-10).ToString("yyyy-MM-dd");
                }
            }
            catch (Exception ex)
            {
                ShowMessage("An unexpected error occurred while loading the page. " + ex.Message, "danger");
            }
        }

        /// <summary>
        /// Populates the form with an existing student's data for editing
        /// (reached via StudentList's Edit button -> Default.aspx?editId=N).
        /// Returns false if no matching record was found.
        /// </summary>
        private bool LoadStudentForEdit(int id)
        {
            using (SqlConnection conn = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand("SELECT * FROM Students WHERE Id = @Id", conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return false;

                    hdnEditId.Value = id.ToString();
                    litFormHeading.Text = "Edit Student";
                    btnSubmit.Text = "Update Registration";

                    txtStudentID.Text = reader["StudentID"].ToString();
                    txtFullName.Text = reader["FullName"].ToString();
                    txtEmail.Text = reader["Email"].ToString();

                    bool emailVerified = Convert.ToBoolean(reader["EmailVerified"]);
                    hdnEmailVerified.Value = emailVerified ? "true" : "false";
                    if (emailVerified)
                    {
                        litEmailStatus.Text = "<span class='text-success fw-semibold'>" +
                            "<i class='fa-solid fa-circle-check me-1'></i>Email Verified</span>";
                    }

                    // txtMobileServer / hdnFullMobile are real server controls, so pre-filling
                    // them here is enough for validation and Submit even if JS never runs.
                    // custom.js additionally reads txtMobileServer on load to populate the
                    // visible intl-tel-input widget with this number.
                    string mobile = reader["MobileNumber"].ToString();
                    txtMobileServer.Text = mobile;
                    hdnFullMobile.Value = mobile;

                    if (reader["Gender"] != DBNull.Value) ddlGender.SelectedValue = reader["Gender"].ToString();

                    DateTime dob = Convert.ToDateTime(reader["DOB"]);
                    txtDOB.Text = dob.ToString("yyyy-MM-dd");

                    // ddlCountry/ddlState/ddlDistrict have no server-side Items (see the fix notes
                    // on txtCountryServer below), so the visible dropdowns can only be populated by
                    // custom.js. These mirrors carry the saved values over to it on page load.
                    txtCountryServer.Text = reader["Country"].ToString();
                    txtStateServer.Text = reader["State"].ToString();
                    txtDistrictServer.Text = reader["District"].ToString();

                    txtAddress.Text = reader["Address"] == DBNull.Value ? "" : reader["Address"].ToString();

                    if (reader["Course"] != DBNull.Value) ddlCourse.SelectedValue = reader["Course"].ToString();
                    if (reader["Semester"] != DBNull.Value) ddlSemester.SelectedValue = reader["Semester"].ToString();

                    string photoPath = reader["PhotoPath"] == DBNull.Value ? "" : reader["PhotoPath"].ToString();
                    hdnExistingPhotoPath.Value = photoPath;
                    imgPreview.Src = string.IsNullOrEmpty(photoPath) ? "Images/default-avatar.png" : photoPath;

                    return true;
                }
            }
        }

        #endregion

        #region Dashboard

        private void LoadDashboardStats()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT
                            (SELECT COUNT(*) FROM Students) AS Total,
                            (SELECT COUNT(*) FROM Students WHERE EmailVerified = 1) AS Verified,
                            (SELECT COUNT(*) FROM Students WHERE CAST(RegistrationDate AS DATE) = CAST(GETDATE() AS DATE)) AS TodayCount,
                            (SELECT COUNT(DISTINCT Country) FROM Students) AS CountryCount", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            litTotalStudents.Text = reader["Total"].ToString();
                            litVerifiedEmails.Text = reader["Verified"].ToString();
                            litTodayRegs.Text = reader["TodayCount"].ToString();
                            litCountryCount.Text = reader["CountryCount"].ToString();
                        }
                    }
                }
            }
            catch
            {
                // Dashboard stats are non-critical; fail silently with zeros already shown
            }
        }

        #endregion

        #region Email Verification

        protected void btnVerifyEmail_Click(object sender, EventArgs e)
        {
            try
            {
                string email = txtEmail.Text.Trim();

                if (string.IsNullOrEmpty(email))
                {
                    ShowMessage("Please enter an email address first.", "warning");
                    return;
                }

                int excludeId;
                int.TryParse(hdnEditId.Value, out excludeId);

                if (IsDuplicateEmail(email, excludeId))
                {
                    ShowMessage("This email is already registered. Please use a different email.", "danger");
                    return;
                }

                // Any previous verification (possibly for a different email) is no longer valid.
                hdnEmailVerified.Value = "false";
                litEmailStatus.Text = "";

                string otp = OTPGenerator.GenerateOTP();
                Session["PendingOtp"] = otp;
                Session["PendingOtpTime"] = DateTime.Now;
                Session["PendingEmail"] = email;

                string sendError;
                bool sent = EmailHelper.SendOtpEmail(email, txtFullName.Text.Trim(), otp, OtpExpiryMinutes, out sendError);

                pnlOtp.Visible = true;
                litOtpMessage.Text = sent
                    ? "<div class='text-success small'><i class='fa-solid fa-paper-plane me-1'></i>OTP Sent Successfully to " + email + "</div>"
                    : "<div class='text-danger small'>Could not send OTP email. " +
                      (string.IsNullOrEmpty(sendError) ? "Please check SMTP configuration." : "Reason: " + sendError) +
                      "</div>";
            }
            catch (Exception ex)
            {
                ShowMessage("Error sending OTP: " + ex.Message, "danger");
            }
        }

        protected void btnVerifyOtp_Click(object sender, EventArgs e)
        {
            try
            {
                string enteredOtp = txtOtp.Text.Trim();
                string storedOtp = Session["PendingOtp"] as string;
                DateTime? otpTime = Session["PendingOtpTime"] as DateTime?;
                string pendingEmail = Session["PendingEmail"] as string;

                if (pendingEmail == null || pendingEmail != txtEmail.Text.Trim())
                {
                    litOtpMessage.Text = "<div class='text-danger small'>Email changed since OTP was sent. Please verify email again.</div>";
                    return;
                }

                OTPGenerator.OtpCheckResult result = OTPGenerator.Validate(enteredOtp, storedOtp, otpTime, OtpExpiryMinutes);

                switch (result)
                {
                    case OTPGenerator.OtpCheckResult.Valid:
                        hdnEmailVerified.Value = "true";
                        litEmailStatus.Text = "<span class='text-success fw-semibold'><i class='fa-solid fa-circle-check me-1'></i>Email Verified</span>";
                        litOtpMessage.Text = "<div class='text-success small'>Email Verified Successfully.</div>";
                        pnlOtp.Visible = false;
                        break;

                    case OTPGenerator.OtpCheckResult.Expired:
                        litOtpMessage.Text = "<div class='text-danger small'>OTP Expired. Please click Resend OTP.</div>";
                        break;

                    case OTPGenerator.OtpCheckResult.NoOtpFound:
                        litOtpMessage.Text = "<div class='text-danger small'>No OTP was found for this email. Please click Verify Email again.</div>";
                        break;

                    default:
                        litOtpMessage.Text = "<div class='text-danger small'>Invalid OTP. Please try again or resend.</div>";
                        break;
                }
            }
            catch (Exception ex)
            {
                litOtpMessage.Text = "<div class='text-danger small'>Error verifying OTP: " + ex.Message + "</div>";
            }
        }

        protected void btnResendOtp_Click(object sender, EventArgs e)
        {
            try
            {
                string email = txtEmail.Text.Trim();
                if (string.IsNullOrEmpty(email))
                {
                    litOtpMessage.Text = "<div class='text-danger small'>Enter your email first.</div>";
                    return;
                }

                string otp = OTPGenerator.GenerateOTP();
                Session["PendingOtp"] = otp;
                Session["PendingOtpTime"] = DateTime.Now;
                Session["PendingEmail"] = email;

                string sendError;
                bool sent = EmailHelper.SendOtpEmail(email, txtFullName.Text.Trim(), otp, OtpExpiryMinutes, out sendError);
                litOtpMessage.Text = sent
                    ? "<div class='text-success small'>OTP Sent Successfully (new code).</div>"
                    : "<div class='text-danger small'>Could not resend OTP. " +
                      (string.IsNullOrEmpty(sendError) ? "" : "Reason: " + sendError) +
                      "</div>";
            }
            catch (Exception ex)
            {
                litOtpMessage.Text = "<div class='text-danger small'>Error: " + ex.Message + "</div>";
            }
        }

        #endregion

        #region Validators

        protected void cvDOB_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime dob;
            if (DateTime.TryParse(args.Value, out dob))
            {
                args.IsValid = dob <= DateTime.Now.AddYears(-10) && dob > DateTime.Now.AddYears(-100);
            }
            else
            {
                args.IsValid = false;
            }
        }

        protected void cvStateOther_ServerValidate(object source, ServerValidateEventArgs args)
        {
            // ddlState's option list is built purely client-side (see custom.js), so
            // ddlState.SelectedValue is never populated on postback. txtStateServer is
            // the hidden mirror that custom.js keeps in sync with the real selection -
            // read that instead.
            // Only required when the user picked "Other" in the State dropdown.
            args.IsValid = txtStateServer.Text.Trim() != "Other" || !string.IsNullOrWhiteSpace(txtStateOther.Text);
        }

        protected void cvDistrictOther_ServerValidate(object source, ServerValidateEventArgs args)
        {
            // Same reasoning as cvStateOther_ServerValidate above - read the hidden mirror.
            // Only required when the user picked "Other" in the District dropdown.
            args.IsValid = txtDistrictServer.Text.Trim() != "Other" || !string.IsNullOrWhiteSpace(txtDistrictOther.Text);
        }

        #endregion

        #region Duplicate Checks

        private bool IsDuplicateEmail(string email, int excludeId = 0)
        {
            using (SqlConnection conn = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Students WHERE Email = @Email AND Id <> @ExcludeId", conn))
            {
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@ExcludeId", excludeId);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private bool IsDuplicateMobile(string mobile, int excludeId = 0)
        {
            using (SqlConnection conn = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Students WHERE MobileNumber = @Mobile AND Id <> @ExcludeId", conn))
            {
                cmd.Parameters.AddWithValue("@Mobile", mobile);
                cmd.Parameters.AddWithValue("@ExcludeId", excludeId);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        #endregion

        #region Submit

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            try
            {
                // Validate Country, State and District.
                // NOTE: ddlCountry / ddlState / ddlDistrict only ever have their real
                // <option> values injected client-side by custom.js (from locations.json).
                // ASP.NET's DropDownList.LoadPostData ignores any posted value that isn't
                // already present in its own server-side Items collection, so
                // ddlCountry.SelectedValue / ddlState.SelectedValue / ddlDistrict.SelectedValue
                // always come back empty here - that's why Submit appeared to silently fail
                // ("Please select Country" even after picking one). custom.js keeps three
                // hidden TextBoxes (txtCountryServer / txtStateServer / txtDistrictServer) in
                // sync with the dropdowns on every change - read those instead.
                string selectedCountry = txtCountryServer.Text.Trim();
                string selectedState = txtStateServer.Text.Trim();
                string selectedDistrict = txtDistrictServer.Text.Trim();

                if (string.IsNullOrWhiteSpace(selectedCountry))
                {
                    ShowMessage("Please select Country.", "danger");
                    return;
                }

                if (string.IsNullOrWhiteSpace(selectedState))
                {
                    ShowMessage("Please select State.", "danger");
                    return;
                }

                if (string.IsNullOrWhiteSpace(selectedDistrict))
                {
                    ShowMessage("Please select District.", "danger");
                    return;
                }

                // Validate remaining controls
                if (!Page.IsValid)
                {
                    string errors = "";

                    foreach (IValidator validator in Page.Validators)
                    {
                        if (!validator.IsValid)
                        {
                            errors += validator.ErrorMessage + "<br/>";
                        }
                    }

                    ShowMessage(errors, "danger");
                    return;
                }

                // Check Email Verification
                if (hdnEmailVerified.Value != "true")
                {
                    ShowMessage("Please verify your email with OTP before submitting.", "warning");
                    return;
                }

                // Check Mobile Number
                string mobile = hdnFullMobile.Value.Trim();

                if (string.IsNullOrEmpty(mobile))
                {
                    ShowMessage("Please enter a valid mobile number.", "warning");
                    return;
                }

                bool isEditMode = !string.IsNullOrEmpty(hdnEditId.Value);
                int editId;
                int.TryParse(hdnEditId.Value, out editId);

                // Duplicate Mobile
                if (IsDuplicateMobile(mobile, editId))
                {
                    ShowMessage("This mobile number is already registered.", "danger");
                    return;
                }

                // Duplicate Email
                if (IsDuplicateEmail(txtEmail.Text.Trim(), editId))
                {
                    ShowMessage("This email is already registered.", "danger");
                    return;
                }

                // ===== KEEP THE REST OF YOUR EXISTING CODE UNCHANGED =====

                // Handle photo upload.
                // In edit mode, keep the student's existing photo unless a new file is chosen -
                // hdnExistingPhotoPath was populated from the DB by LoadStudentForEdit().
                string photoPath = string.IsNullOrEmpty(hdnExistingPhotoPath.Value) ? null : hdnExistingPhotoPath.Value;
                string photoAbsolutePath = null;
                if (fuPhoto.HasFile)
                {
                    string ext = Path.GetExtension(fuPhoto.FileName).ToLower();
                    string[] allowed = { ".jpg", ".jpeg", ".png" };
                    if (Array.IndexOf(allowed, ext) == -1)
                    {
                        ShowMessage("Only JPG, JPEG, PNG images are allowed.", "danger");
                        return;
                    }
                    if (fuPhoto.PostedFile.ContentLength > 2 * 1024 * 1024)
                    {
                        ShowMessage("Photo size must not exceed 2MB.", "danger");
                        return;
                    }

                    string uniqueName = txtStudentID.Text + "_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ext;
                    string folder = Server.MapPath("~/Uploads/Students/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    photoAbsolutePath = Path.Combine(folder, uniqueName);
                    fuPhoto.SaveAs(photoAbsolutePath);
                    photoPath = "Uploads/Students/" + uniqueName;
                }

                DateTime dob = DateTime.Parse(txtDOB.Text);

                // If the user picked "Other", store the free-text value they typed instead of the literal word "Other".
                string finalState = (selectedState == "Other")
                    ? txtStateOther.Text.Trim()
                    : selectedState;
                string finalDistrict = (selectedDistrict == "Other")
                    ? txtDistrictOther.Text.Trim()
                    : selectedDistrict;

                if (isEditMode)
                {
                    using (SqlConnection conn = new SqlConnection(ConnStr))
                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE Students SET
                            FullName = @FullName, Email = @Email, EmailVerified = 1, MobileNumber = @Mobile,
                            Country = @Country, State = @State, District = @District, Address = @Address,
                            Gender = @Gender, DOB = @DOB, Course = @Course, Semester = @Semester, PhotoPath = @PhotoPath
                        WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", editId);
                        cmd.Parameters.AddWithValue("@FullName", txtFullName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@Mobile", mobile);
                        cmd.Parameters.AddWithValue("@Country", selectedCountry);
                        cmd.Parameters.AddWithValue("@State", finalState);
                        cmd.Parameters.AddWithValue("@District", finalDistrict);
                        cmd.Parameters.AddWithValue("@Address", (object)txtAddress.Text.Trim() ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Gender", ddlGender.SelectedValue);
                        cmd.Parameters.AddWithValue("@DOB", dob);
                        cmd.Parameters.AddWithValue("@Course", ddlCourse.SelectedValue);
                        cmd.Parameters.AddWithValue("@Semester", ddlSemester.SelectedValue);
                        cmd.Parameters.AddWithValue("@PhotoPath", (object)photoPath ?? DBNull.Value);

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }

                    Session["StudentListMessage"] = "Student record updated successfully.";
                    Response.Redirect("StudentList.aspx", false);
                    return;
                }

                using (SqlConnection conn = new SqlConnection(ConnStr))
                using (SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO Students
                        (StudentID, FullName, Email, EmailVerified, MobileNumber, Country, State, District,
                         Address, Gender, DOB, Course, Semester, PhotoPath, RegistrationDate)
                    VALUES
                        (@StudentID, @FullName, @Email, 1, @Mobile, @Country, @State, @District,
                         @Address, @Gender, @DOB, @Course, @Semester, @PhotoPath, GETDATE())", conn))
                {
                    cmd.Parameters.AddWithValue("@StudentID", txtStudentID.Text);
                    cmd.Parameters.AddWithValue("@FullName", txtFullName.Text.Trim());
                    cmd.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@Mobile", mobile);
                    cmd.Parameters.AddWithValue("@Country", selectedCountry);
                    cmd.Parameters.AddWithValue("@State", finalState);
                    cmd.Parameters.AddWithValue("@District", finalDistrict);
                    cmd.Parameters.AddWithValue("@Address", (object)txtAddress.Text.Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Gender", ddlGender.SelectedValue);
                    cmd.Parameters.AddWithValue("@DOB", dob);
                    cmd.Parameters.AddWithValue("@Course", ddlCourse.SelectedValue);
                    cmd.Parameters.AddWithValue("@Semester", ddlSemester.SelectedValue);
                    cmd.Parameters.AddWithValue("@PhotoPath", (object)photoPath ?? DBNull.Value);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                // Send admin notification (non-blocking for user flow)
                try
                {
                    EmailHelper.SendAdminNotification(txtFullName.Text.Trim(), txtStudentID.Text, txtEmail.Text.Trim(),
                        selectedCountry, DateTime.Now, photoAbsolutePath);
                }
                catch { /* admin email failure should not block registration */ }

                Session["LastRegisteredStudentId"] = txtStudentID.Text;
                Response.Redirect("Success.aspx?sid=" + Server.UrlEncode(txtStudentID.Text), false);
            }
            catch (Exception ex)
            {
                ShowMessage("Registration failed: " + ex.Message, "danger");
            }
        }

        #endregion

        #region Reset / Cancel

        protected void btnReset_Click(object sender, EventArgs e)
        {
            Response.Redirect("Default.aspx", false);
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            Response.Redirect("StudentList.aspx", false);
        }

        #endregion

        #region Helpers

        private void ShowMessage(string message, string type)
        {
            litServerMessage.Text =
                "<div class='alert alert-" + type + " alert-dismissible fade show' role='alert'>" +
                message +
                "<button type='button' class='btn-close' data-bs-dismiss='alert'></button></div>";
        }

        #endregion
    }
}