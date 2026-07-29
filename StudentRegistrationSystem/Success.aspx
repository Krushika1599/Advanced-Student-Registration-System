<%@ Page Title="Registration Successful" Language="C#" AutoEventWireup="true" CodeBehind="Success.aspx.cs" Inherits="StudentRegistrationSystem.Success" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Registration Successful</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.1/css/all.min.css" rel="stylesheet" />
    <link href="https://fonts.googleapis.com/css2?family=Poppins:wght@300;400;500;600;700&display=swap" rel="stylesheet" />
    <link href="CSS/style.css" rel="stylesheet" />
</head>
<body>
    <form id="form1" runat="server">
        <div class="container d-flex align-items-center justify-content-center" style="min-height:100vh;">
            <div class="glass-card p-5 text-center" style="max-width:480px;">
                <div class="success-check">
                    <i class="fa-solid fa-check fa-3x text-white"></i>
                </div>
                <h2 class="mb-2">Registration Successful!</h2>
                <p class="text-muted mb-3">Your student profile has been created.</p>
                <div class="border rounded p-3 mb-4 bg-light bg-opacity-50">
                    <small class="text-muted d-block">Your Student ID</small>
                    <h3 class="fw-bold text-primary mb-0"><asp:Literal ID="litStudentId" runat="server" /></h3>
                </div>
                <div class="d-flex gap-2 justify-content-center flex-wrap">
                    <asp:HyperLink ID="lnkBack" runat="server" NavigateUrl="~/Default.aspx" CssClass="btn btn-outline-primary">
                        <i class="fa-solid fa-arrow-left me-1"></i>Register Another
                    </asp:HyperLink>
                    <asp:HyperLink ID="lnkViewStudents" runat="server" NavigateUrl="~/StudentList.aspx" CssClass="btn btn-gradient-primary">
                        <i class="fa-solid fa-list me-1"></i>View Students
                    </asp:HyperLink>
                </div>
            </div>
        </div>
    </form>
</body>
</html>
