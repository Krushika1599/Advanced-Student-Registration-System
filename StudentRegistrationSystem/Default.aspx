<%@ Page Title="Student Registration" Language="C#" AutoEventWireup="true" EnableEventValidation="false" CodeBehind="Default.aspx.cs" Inherits="StudentRegistrationSystem.Default" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Student Registration System</title>

    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.1/css/all.min.css" rel="stylesheet" />
    <link href="https://fonts.googleapis.com/css2?family=Poppins:wght@300;400;500;600;700&display=swap" rel="stylesheet" />
    <link href="https://cdnjs.cloudflare.com/ajax/libs/intl-tel-input/17.0.19/css/intlTelInput.min.css" rel="stylesheet" />
    <link href="CSS/style.css" rel="stylesheet" />
</head>
<body data-postback='<%= this.IsPostBack ? "true" : "false" %>'>
    <form id="form1" runat="server">
        <asp:ScriptManager ID="ScriptManager1" runat="server" EnablePartialRendering="true" />

        <script type="text/javascript">
            // DIAGNOSTIC + SAFETY NET for async postbacks (UpdatePanel).
            // If ScriptResource.axd / MicrosoftAjax fails to load, or an
            // async postback throws server-side, the previous page gave
            // NO feedback at all - buttons just looked dead. This surfaces
            // whatever actually happened so it's no longer invisible.
            window.addEventListener("error", function (e) {
                console.error("[page error]", e.message, "at", e.filename + ":" + e.lineno);
            });

            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                var prm = Sys.WebForms.PageRequestManager.getInstance();
                prm.add_initializeRequest(function () {
                    console.log("[UpdatePanel] async postback starting...");
                });
                prm.add_endRequest(function (sender, args) {
                    if (args.get_error()) {
                        console.error("[UpdatePanel] async postback error:", args.get_error().message);
                        alert("Something went wrong processing that click:\n" + args.get_error().message);
                        args.set_errorHandled(true);
                    } else {
                        console.log("[UpdatePanel] async postback completed OK.");
                    }
                });
            } else {
                // This log tells you immediately whether the ScriptManager's
                // own MicrosoftAjax script even loaded. If you never see
                // "[UpdatePanel]..." logs in the console when clicking
                // Verify Email / Submit, this branch is what's running -
                // meaning the ASP.NET AJAX runtime itself never initialized
                // (commonly a Web.config handler/module registration issue,
                // or ScriptResource.axd/WebResource.axd being blocked).
                console.warn("[page] Sys.WebForms.PageRequestManager not found - " +
                    "UpdatePanel async postbacks will not work. Check that " +
                    "ScriptResource.axd and WebResource.axd are reachable " +
                    "(check the Network tab for 404s on those two URLs).");
            }
        </script>

        <!-- ===================== NAVBAR ===================== -->
        <nav class="navbar navbar-expand-lg navbar-app no-print">
            <div class="container">
                <a class="navbar-brand" href="Default.aspx"><i class="fa-solid fa-graduation-cap me-2"></i>Student Registration</a>
                <div class="ms-auto d-flex align-items-center gap-3">
                    <a class="nav-link" href="StudentList.aspx"><i class="fa-solid fa-list me-1"></i>Student List</a>
                    <button type="button" class="btn btn-sm btn-outline-light" onclick="toggleDarkMode()">
                        <i class="fa-solid fa-moon"></i>
                    </button>
                </div>
            </div>
        </nav>

        <div id="appLoader" class="app-loader" style="display:none;">
            <div class="spinner-ring"></div>
        </div>

        <div class="container my-4">

            <!-- ===================== DASHBOARD STATS ===================== -->
            <div class="row g-3 mb-4">
                <div class="col-md-3 col-6">
                    <div class="stat-card bg1">
                        <div class="d-flex justify-content-between align-items-center">
                            <div>
                                <small>Total Students</small>
                                <h2><asp:Literal ID="litTotalStudents" runat="server">0</asp:Literal></h2>
                            </div>
                            <i class="fa-solid fa-users fa-2x opacity-75"></i>
                        </div>
                    </div>
                </div>
                <div class="col-md-3 col-6">
                    <div class="stat-card bg2">
                        <div class="d-flex justify-content-between align-items-center">
                            <div>
                                <small>Verified Emails</small>
                                <h2><asp:Literal ID="litVerifiedEmails" runat="server">0</asp:Literal></h2>
                            </div>
                            <i class="fa-solid fa-envelope-circle-check fa-2x opacity-75"></i>
                        </div>
                    </div>
                </div>
                <div class="col-md-3 col-6">
                    <div class="stat-card bg3">
                        <div class="d-flex justify-content-between align-items-center">
                            <div>
                                <small>Today's Registrations</small>
                                <h2><asp:Literal ID="litTodayRegs" runat="server">0</asp:Literal></h2>
                            </div>
                            <i class="fa-solid fa-calendar-day fa-2x opacity-75"></i>
                        </div>
                    </div>
                </div>
                <div class="col-md-3 col-6">
                    <div class="stat-card bg4">
                        <div class="d-flex justify-content-between align-items-center">
                            <div>
                                <small>Countries</small>
                                <h2><asp:Literal ID="litCountryCount" runat="server">0</asp:Literal></h2>
                            </div>
                            <i class="fa-solid fa-earth-americas fa-2x opacity-75"></i>
                        </div>
                    </div>
                </div>
            </div>

            <!-- ===================== REGISTRATION FORM ===================== -->
            <div class="glass-card p-4 p-md-5">
                <h3 class="mb-4"><i class="fa-solid fa-user-plus me-2"></i><asp:Literal ID="litFormHeading" runat="server">New Student Registration</asp:Literal></h3>

                <asp:UpdatePanel ID="upMain" runat="server" UpdateMode="Conditional">
                <ContentTemplate>

                    <asp:Literal ID="litServerMessage" runat="server" />

                    <asp:UpdateProgress ID="upProgEmail" runat="server" AssociatedUpdatePanelID="upMain">
                        <ProgressTemplate>
                            <div class="alert alert-info small mb-3">
                                <i class="fa-solid fa-spinner fa-spin me-1"></i> Working... please wait.
                            </div>
                        </ProgressTemplate>
                    </asp:UpdateProgress>

                    <div class="row g-3">

                        <!-- Student ID (auto) -->
                        <div class="col-md-4">
                            <label class="form-label fw-semibold">Student ID</label>
                            <asp:TextBox ID="txtStudentID" runat="server" CssClass="form-control" ReadOnly="true" />
                        </div>

                        <!-- Full Name -->
                        <div class="col-md-8">
                            <label class="form-label fw-semibold">Full Name <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtFullName" runat="server" CssClass="form-control" placeholder="Enter full name" MaxLength="150" />
                            <asp:RequiredFieldValidator ID="rfvFullName" runat="server" ControlToValidate="txtFullName"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Full name is required." ValidationGroup="Register" />
                            <asp:RegularExpressionValidator ID="revFullName" runat="server" ControlToValidate="txtFullName"
                                ValidationExpression="^[a-zA-Z .]{2,150}$" CssClass="text-danger small" Display="Dynamic"
                                ErrorMessage="Name may only contain letters and spaces." ValidationGroup="Register" />
                        </div>

                        <!-- Email + Verify -->
                        <div class="col-md-8">
                            <label class="form-label fw-semibold">Email <span class="text-danger">*</span></label>
                            <div class="input-group">
                                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" placeholder="you@example.com" />
                                <asp:Button ID="btnVerifyEmail" runat="server" Text="Verify Email" CssClass="btn btn-gradient-primary"
                                    OnClick="btnVerifyEmail_Click" CausesValidation="true" ValidationGroup="EmailOnly" />
                            </div>
                            <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ControlToValidate="txtEmail"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Email is required." ValidationGroup="Register" />
                            <asp:RegularExpressionValidator ID="revEmail" runat="server" ControlToValidate="txtEmail"
                                ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" CssClass="text-danger small" Display="Dynamic"
                                ErrorMessage="Enter a valid email address." ValidationGroup="Register" />
                            <asp:RequiredFieldValidator ID="rfvEmailOnly" runat="server" ControlToValidate="txtEmail"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Enter email first." ValidationGroup="EmailOnly" />
                            <asp:RegularExpressionValidator ID="revEmailOnly" runat="server" ControlToValidate="txtEmail"
                                ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" CssClass="text-danger small" Display="Dynamic"
                                ErrorMessage="Enter a valid email address." ValidationGroup="EmailOnly" />
                        </div>
                        <div class="col-md-4 d-flex align-items-end">
                            <asp:Literal ID="litEmailStatus" runat="server" />
                        </div>

                        <!-- OTP row (shown after Verify Email clicked) -->
                        <asp:Panel ID="pnlOtp" runat="server" CssClass="col-12" Visible="false">
                            <div class="row g-3 align-items-end border rounded p-3 bg-light bg-opacity-50">
                                <div class="col-md-4">
                                    <label class="form-label fw-semibold">Enter OTP <span class="text-danger">*</span></label>
                                    <asp:TextBox ID="txtOtp" runat="server" CssClass="form-control" MaxLength="6" placeholder="6 digit OTP" />
                                </div>
                                <div class="col-md-4">
                                    <asp:Button ID="btnVerifyOtp" runat="server" Text="Verify OTP" CssClass="btn btn-gradient-success w-100"
                                        OnClick="btnVerifyOtp_Click" ValidationGroup="OtpOnly" />
                                </div>
                                <div class="col-md-4">
                                    <asp:Button ID="btnResendOtp" runat="server" Text="Resend OTP" CssClass="btn btn-outline-secondary w-100"
                                        OnClick="btnResendOtp_Click" CausesValidation="false" />
                                </div>
                                <div class="col-12">
                                    <asp:Literal ID="litOtpMessage" runat="server" />
                                </div>
                            </div>
                        </asp:Panel>

                        <asp:HiddenField ID="hdnEmailVerified" runat="server" Value="false" />

                        <%-- Set server-side when arriving via Default.aspx?editId=N (StudentList's Edit button).
                             Empty means this is a brand-new registration; btnSubmit_Click branches on this. --%>
                        <asp:HiddenField ID="hdnEditId" runat="server" Value="" />
                        <%-- Keeps the current PhotoPath while editing, so leaving the file picker
                             empty on Submit does not wipe out the student's existing photo. --%>
                        <asp:HiddenField ID="hdnExistingPhotoPath" runat="server" Value="" />

                        <!-- Mobile -->
                        <div class="col-md-6">
                            <label class="form-label fw-semibold">Mobile Number <span class="text-danger">*</span></label>
                            <input type="tel" id="txtMobile" class="form-control" placeholder="Mobile number" />
                            <span id="mobileValidIcon" class="field-valid-icon" style="display:none;"><i class="fa-solid fa-circle-check"></i> Valid</span>
                            <div id="mobileInvalidMsg" class="text-danger small" style="display:none;">Enter a valid mobile number.</div>
                            <asp:HiddenField ID="hdnFullMobile" runat="server" ClientIDMode="Static" />
                            <asp:TextBox ID="txtMobileServer" runat="server" CssClass="d-none" />
                            <asp:RequiredFieldValidator ID="rfvMobile" runat="server" ControlToValidate="txtMobileServer"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Mobile number is required." ValidationGroup="Register" />
                        </div>

                        <!-- Gender -->
                        <div class="col-md-3">
                            <label class="form-label fw-semibold">Gender <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlGender" runat="server" CssClass="form-select">
                                <asp:ListItem Text="-- Select --" Value="" />
                                <asp:ListItem Text="Male" Value="Male" />
                                <asp:ListItem Text="Female" Value="Female" />
                                <asp:ListItem Text="Other" Value="Other" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="rfvGender" runat="server" ControlToValidate="ddlGender"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Select gender." ValidationGroup="Register" />
                        </div>

                        <!-- DOB -->
                        <div class="col-md-3">
                            <label class="form-label fw-semibold">Date of Birth <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtDOB" runat="server" CssClass="form-control" TextMode="Date" />
                            <asp:RequiredFieldValidator ID="rfvDOB" runat="server" ControlToValidate="txtDOB"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="DOB is required." ValidationGroup="Register" />
                            <asp:CustomValidator ID="cvDOB" runat="server" ControlToValidate="txtDOB" CssClass="text-danger small"
                                Display="Dynamic" ErrorMessage="Student must be at least 10 years old." OnServerValidate="cvDOB_ServerValidate" ValidationGroup="Register" />
                        </div>

                        <!-- Country / State / District -->
                        <div class="col-md-4">
                            <label class="form-label fw-semibold">Country <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlCountry" runat="server" CssClass="form-select">
                                <asp:ListItem Text="-- Select Country --" Value="" />
                            </asp:DropDownList>
                            <%--
                                ddlCountry's real <option> list is injected entirely by custom.js
                                from locations.json, so ASP.NET's own DropDownList.Items never
                                contains those values. On postback, DropDownList.LoadPostData only
                                accepts posted values that already exist in its Items collection -
                                anything else is ignored, so ddlCountry.SelectedValue always came
                                back empty server-side even after the user visibly picked a country.
                                This hidden TextBox is kept in sync with ddlCountry by custom.js
                                (SEL_COUNTRY_SERVER_MIRROR) and is what the server actually reads.
                            --%>
                            <asp:TextBox ID="txtCountryServer" runat="server" CssClass="d-none" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label fw-semibold">State <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlState" runat="server" CssClass="form-select">
                                <asp:ListItem Text="-- Select State --" Value="" />
                            </asp:DropDownList>
                            
                            <asp:TextBox ID="txtStateOther" runat="server" CssClass="form-control mt-2 other-input"
                                placeholder="Enter State name" Style="display:none;" MaxLength="100" />
                            <asp:CustomValidator ID="cvStateOther" runat="server" ControlToValidate="txtStateOther"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Please enter the state name."
                                OnServerValidate="cvStateOther_ServerValidate" ValidationGroup="Register" />
                            <%-- Same problem/fix as txtCountryServer above, kept in sync by custom.js (SEL_STATE_SERVER_MIRROR). --%>
                            <asp:TextBox ID="txtStateServer" runat="server" CssClass="d-none" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label fw-semibold">District <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlDistrict" runat="server" CssClass="form-select">
                                <asp:ListItem Text="-- Select District --" Value="" />
                            </asp:DropDownList>
                            
                            <asp:TextBox ID="txtDistrictOther" runat="server" CssClass="form-control mt-2 other-input"
                                placeholder="Enter District name" Style="display:none;" MaxLength="100" />
                            <asp:CustomValidator ID="cvDistrictOther" runat="server" ControlToValidate="txtDistrictOther"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Please enter the district name."
                                OnServerValidate="cvDistrictOther_ServerValidate" ValidationGroup="Register" />
                            <%-- Same problem/fix as txtCountryServer above, kept in sync by custom.js (SEL_DISTRICT_SERVER_MIRROR). --%>
                            <asp:TextBox ID="txtDistrictServer" runat="server" CssClass="d-none" />
                        </div>

                        <!-- Address -->
                        <div class="col-12">
                            <label class="form-label fw-semibold">Address</label>
                            <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="400" />
                            <div class="text-end small text-muted" id="addressCharCount">0 / 400</div>
                        </div>

                        <!-- Course / Semester -->
                        <div class="col-md-6">
                            <label class="form-label fw-semibold">Course <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlCourse" runat="server" CssClass="form-select">
                                <asp:ListItem Text="-- Select Course --" Value="" />
                                <asp:ListItem Text="B.Tech Computer Science" />
                                <asp:ListItem Text="B.Tech Mechanical" />
                                <asp:ListItem Text="BCA" />
                                <asp:ListItem Text="MCA" />
                                <asp:ListItem Text="B.Sc Physics" />
                                <asp:ListItem Text="MBA" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="rfvCourse" runat="server" ControlToValidate="ddlCourse"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Select course." ValidationGroup="Register" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label fw-semibold">Semester <span class="text-danger">*</span></label>
                            <asp:DropDownList ID="ddlSemester" runat="server" CssClass="form-select">
                                <asp:ListItem Text="-- Select Semester --" Value="" />
                                <asp:ListItem Text="1" /><asp:ListItem Text="2" /><asp:ListItem Text="3" />
                                <asp:ListItem Text="4" /><asp:ListItem Text="5" /><asp:ListItem Text="6" />
                                <asp:ListItem Text="7" /><asp:ListItem Text="8" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="rfvSemester" runat="server" ControlToValidate="ddlSemester"
                                CssClass="text-danger small" Display="Dynamic" ErrorMessage="Select semester." ValidationGroup="Register" />
                        </div>

                        <!-- Photo -->
                        <div class="col-md-4 text-center">
                            <label class="form-label fw-semibold d-block">Profile Photo</label>
                            <img id="imgPreview" runat="server" class="photo-preview mb-2" src="Images/default-avatar.png" style="display:inline-block;" />
                        </div>
                        <div class="col-md-8 align-self-center">
                            <asp:FileUpload ID="fuPhoto" runat="server" CssClass="form-control" ClientIDMode="Static" />
                            <div class="form-text">JPG, JPEG, PNG only. Maximum size 2MB.</div>
                            <asp:RegularExpressionValidator ID="revPhoto" runat="server" ControlToValidate="fuPhoto"
                                ValidationExpression="^.+\.(jpg|jpeg|png|JPG|JPEG|PNG)$" CssClass="text-danger small"
                                Display="Dynamic" ErrorMessage="Only jpg, jpeg, png files allowed." ValidationGroup="Register" />
                        </div>

                    </div>

                    <hr class="my-4" />

                    <div class="d-flex flex-wrap gap-2 justify-content-end">
                        <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn btn-outline-secondary"
                            CausesValidation="false" OnClick="btnCancel_Click" />
                        <asp:Button ID="btnReset" runat="server" Text="Reset" CssClass="btn btn-outline-danger"
                            CausesValidation="false" OnClick="btnReset_Click" />
                        <asp:Button ID="btnSubmit" runat="server" Text="Submit Registration" CssClass="btn btn-gradient-primary px-4"
                            OnClick="btnSubmit_Click" ValidationGroup="Register" />
                    </div>

                </ContentTemplate>
                <Triggers>
                    <asp:AsyncPostBackTrigger ControlID="btnVerifyEmail" EventName="Click" />
                    <asp:AsyncPostBackTrigger ControlID="btnVerifyOtp" EventName="Click" />
                    <asp:AsyncPostBackTrigger ControlID="btnResendOtp" EventName="Click" />
                    <%--
                        FIX: btnSubmit must NOT be an AsyncPostBackTrigger.
                        This panel contains fuPhoto (asp:FileUpload), which forces the <form> to
                        enctype="multipart/form-data". The UpdatePanel/PageRequestManager AJAX
                        mechanism cannot transmit multipart form data over its async XHR channel,
                        so clicking Submit made the browser fall back to a plain full-page
                        submission while the server still tried to return a partial-render
                        fragment for the panel. The browser then rendered that raw fragment,
                        which is what looked like every field on the form vanishing.
                        Declaring it as a PostBackTrigger forces a normal full postback for this
                        button only (Verify Email / Verify OTP / Resend OTP remain async, unaffected),
                        which is also required for fuPhoto.HasFile / SaveAs to work correctly.
                    --%>
                    <asp:PostBackTrigger ControlID="btnSubmit" />
                </Triggers>
                </asp:UpdatePanel>
            </div>
        </div>

        <!-- ===================== FOOTER ===================== -->
        <footer class="app-footer text-center no-print">
            <div class="container">
                <small>&copy; <%= DateTime.Now.Year %> Student Registration System. Built with ASP.NET Web Forms.</small>
            </div>
        </footer>

        <script src="https://code.jquery.com/jquery-3.7.1.min.js"></script>
        <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
        <script src="https://cdnjs.cloudflare.com/ajax/libs/intl-tel-input/17.0.19/js/intlTelInput.min.js"></script>
        <script src="JS/custom.js"></script>
    </form>
</body>
</html>
