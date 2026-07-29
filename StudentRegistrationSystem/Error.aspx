<%@ Page Title="Error" Language="C#" AutoEventWireup="true" CodeBehind="Error.aspx.cs" Inherits="StudentRegistrationSystem.ErrorPage" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <title>Something went wrong</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="CSS/style.css" rel="stylesheet" />
</head>
<body>
    <form id="form1" runat="server">
        <div class="container d-flex align-items-center justify-content-center" style="min-height:100vh;">
            <div class="glass-card p-5 text-center" style="max-width:480px;">
                <i class="fa-solid fa-triangle-exclamation fa-3x text-danger mb-3"></i>
                <h2>Oops! Something went wrong.</h2>
                <p class="text-muted">Please try again, or return to the homepage.</p>
                <a href="Default.aspx" class="btn btn-gradient-primary">Go to Homepage</a>
            </div>
        </div>
    </form>
</body>
</html>
