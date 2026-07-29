<%@ Page Title="Student List" Language="C#" AutoEventWireup="true" CodeBehind="StudentList.aspx.cs" Inherits="StudentRegistrationSystem.StudentList" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Student List</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.1/css/all.min.css" rel="stylesheet" />
    <link href="https://fonts.googleapis.com/css2?family=Poppins:wght@300;400;500;600;700&display=swap" rel="stylesheet" />
    <link href="CSS/style.css" rel="stylesheet" />
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager ID="ScriptManager1" runat="server" EnablePartialRendering="true" />

        <nav class="navbar navbar-expand-lg navbar-app no-print">
            <div class="container">
                <a class="navbar-brand" href="Default.aspx"><i class="fa-solid fa-graduation-cap me-2"></i>Student Registration</a>
                <div class="ms-auto d-flex align-items-center gap-3">
                    <a class="nav-link" href="Default.aspx"><i class="fa-solid fa-user-plus me-1"></i>New Registration</a>
                </div>
            </div>
        </nav>

        <div class="container my-4">

            <div class="text-center mb-4 d-none d-print-block">
                <h2>Student Registration System</h2>
                <p>Registered Students Report — Printed on <%= DateTime.Now.ToString("dd MMM yyyy hh:mm tt") %></p>
            </div>

            <!-- ===================== SEARCH PANEL ===================== -->
            <div class="glass-card p-4 mb-4 no-print">
                <h5 class="mb-3"><i class="fa-solid fa-magnifying-glass me-2"></i>Search Students</h5>
                <div class="row g-2">
                    <div class="col-md-3">
                        <asp:TextBox ID="txtSearchName" runat="server" CssClass="form-control" placeholder="Name / Student ID" />
                    </div>
                    <div class="col-md-3">
                        <asp:TextBox ID="txtSearchEmail" runat="server" CssClass="form-control" placeholder="Email" />
                    </div>
                    <div class="col-md-2">
                        <asp:TextBox ID="txtSearchCountry" runat="server" CssClass="form-control" placeholder="Country" />
                    </div>
                    <div class="col-md-2">
                        <asp:DropDownList ID="ddlSearchCourse" runat="server" CssClass="form-select">
                            <asp:ListItem Text="All Courses" Value="" />
                            <asp:ListItem Text="B.Tech Computer Science" />
                            <asp:ListItem Text="B.Tech Mechanical" />
                            <asp:ListItem Text="BCA" />
                            <asp:ListItem Text="MCA" />
                            <asp:ListItem Text="B.Sc Physics" />
                            <asp:ListItem Text="MBA" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-2">
                        <asp:TextBox ID="txtSearchDate" runat="server" CssClass="form-control" TextMode="Date" />
                    </div>
                </div>
                <div class="mt-3 d-flex flex-wrap gap-2">
                    <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn btn-gradient-primary" OnClick="btnSearch_Click" />
                    <asp:Button ID="btnResetSearch" runat="server" Text="Reset" CssClass="btn btn-outline-secondary" OnClick="btnResetSearch_Click" CausesValidation="false" />
                    <asp:Button ID="btnRefresh" runat="server" Text="Refresh" CssClass="btn btn-outline-primary" OnClick="btnRefresh_Click" CausesValidation="false" />
                    <button type="button" class="btn btn-outline-dark" onclick="printStudentGrid()"><i class="fa-solid fa-print me-1"></i>Print</button>
                    <asp:Button ID="btnExportExcel" runat="server" Text="Export Excel" CssClass="btn btn-gradient-success" OnClick="btnExportExcel_Click" CausesValidation="false" />
                </div>
            </div>

            <asp:Literal ID="litMessage" runat="server" />

            <!-- ===================== GRIDVIEW ===================== -->
            <div class="glass-card p-3">
                <div class="table-responsive">
                    <asp:GridView ID="gvStudents" runat="server" CssClass="table table-students align-middle mb-0"
                        AutoGenerateColumns="false" DataKeyNames="Id" AllowPaging="true" AllowSorting="true"
                        PageSize="10" OnPageIndexChanging="gvStudents_PageIndexChanging" OnSorting="gvStudents_Sorting"
                        OnRowCommand="gvStudents_RowCommand" OnRowDataBound="gvStudents_RowDataBound"
                        EmptyDataText="No students found.">
                        <Columns>
                            <asp:TemplateField HeaderText="Photo">
                                <ItemTemplate>
                                    <img class="thumb-photo" src='<%# string.IsNullOrEmpty(Eval("PhotoPath").ToString()) ? "Images/default-avatar.png" : Eval("PhotoPath") %>' alt="photo" />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="StudentID" HeaderText="Student ID" SortExpression="StudentID" ItemStyle-CssClass="searchable" />
                            <asp:BoundField DataField="FullName" HeaderText="Name" SortExpression="FullName" ItemStyle-CssClass="searchable" />
                            <asp:BoundField DataField="Email" HeaderText="Email" SortExpression="Email" ItemStyle-CssClass="searchable" />
                            <asp:BoundField DataField="MobileNumber" HeaderText="Mobile" SortExpression="MobileNumber" />
                            <asp:BoundField DataField="Country" HeaderText="Country" SortExpression="Country" />
                            <asp:BoundField DataField="State" HeaderText="State" SortExpression="State" />
                            <asp:BoundField DataField="District" HeaderText="District" SortExpression="District" />
                            <asp:BoundField DataField="Course" HeaderText="Course" SortExpression="Course" />
                            <asp:BoundField DataField="Semester" HeaderText="Sem" SortExpression="Semester" />
                            <asp:BoundField DataField="RegistrationDate" HeaderText="Registered On" SortExpression="RegistrationDate" DataFormatString="{0:dd MMM yyyy}" />
                            <asp:TemplateField HeaderText="Status">
                                <ItemTemplate>
                                    <span class='badge <%# (bool)Eval("EmailVerified") ? "badge-verified" : "badge-unverified" %>'>
                                        <%# (bool)Eval("EmailVerified") ? "Verified" : "Unverified" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Actions" ItemStyle-CssClass="no-print">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnView" runat="server" CommandName="ViewStudent" CommandArgument='<%# Eval("Id") %>'
                                        CssClass="btn btn-sm btn-outline-primary me-1" ToolTip="View"><i class="fa-solid fa-eye"></i></asp:LinkButton>
                                    <asp:LinkButton ID="btnEdit" runat="server" CommandName="EditStudent" CommandArgument='<%# Eval("Id") %>'
                                        CssClass="btn btn-sm btn-outline-warning me-1" ToolTip="Edit"><i class="fa-solid fa-pen"></i></asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CommandName="DeleteStudent" CommandArgument='<%# Eval("Id") %>'
                                        CssClass="btn btn-sm btn-outline-danger" ToolTip="Delete"
                                        OnClientClick="return confirm('Are you sure you want to delete this student record?');"><i class="fa-solid fa-trash"></i></asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <PagerStyle CssClass="no-print" />
                    </asp:GridView>
                </div>
            </div>

            <!-- ===================== VIEW MODAL ===================== -->
            <asp:Panel ID="pnlViewModal" runat="server" CssClass="modal fade" Visible="true">
                <div class="modal-dialog modal-dialog-centered">
                    <div class="modal-content p-3">
                        <div class="modal-header">
                            <h5 class="modal-title">Student Details</h5>
                            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                        </div>
                        <div class="modal-body">
                            <asp:Literal ID="litStudentDetail" runat="server" />
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </div>

        <footer class="app-footer text-center no-print">
            <div class="container"><small>&copy; <%= DateTime.Now.Year %> Student Registration System.</small></div>
        </footer>

        <script src="https://code.jquery.com/jquery-3.7.1.min.js"></script>
        <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
        <script src="JS/custom.js"></script>
    </form>
</body>
</html>
