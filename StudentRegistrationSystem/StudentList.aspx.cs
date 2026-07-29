using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using StudentRegistrationSystem.Helpers;

namespace StudentRegistrationSystem
{
    public partial class StudentList : Page
    {
        #region Fields

        private string ConnStr => ConfigurationManager.ConnectionStrings["StudentRegistrationDB"].ConnectionString;

        private string SortExpression
        {
            get { return ViewState["SortExpr"] as string ?? "RegistrationDate"; }
            set { ViewState["SortExpr"] = value; }
        }

        private string SortDirection
        {
            get { return ViewState["SortDir"] as string ?? "DESC"; }
            set { ViewState["SortDir"] = value; }
        }

        #endregion

        #region Page Load

        protected void Page_Load(object sender, EventArgs e)
        {
            try
            {
                if (!IsPostBack)
                {
                    BindGrid();

                    string msg = Session["StudentListMessage"] as string;
                    if (!string.IsNullOrEmpty(msg))
                    {
                        ShowMessage(msg, "success");
                        Session["StudentListMessage"] = null;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Error loading student list: " + ex.Message, "danger");
            }
        }

        #endregion

        #region Data Binding

        private DataTable GetFilteredData()
        {
            DataTable dt = new DataTable();

            using (SqlConnection conn = new SqlConnection(ConnStr))
            {
                string query = @"
                    SELECT Id, StudentID, FullName, Email, EmailVerified, MobileNumber, Country, State, District,
                           Address, Gender, DOB, Course, Semester, PhotoPath, RegistrationDate
                    FROM Students
                    WHERE (@Name = '' OR FullName LIKE '%' + @Name + '%' OR StudentID LIKE '%' + @Name + '%')
                      AND (@Email = '' OR Email LIKE '%' + @Email + '%')
                      AND (@Country = '' OR Country LIKE '%' + @Country + '%')
                      AND (@Course = '' OR Course = @Course)
                      AND (@RegDate IS NULL OR CAST(RegistrationDate AS DATE) = @RegDate)
                    ORDER BY " + SanitizeSortColumn(SortExpression) + " " + (SortDirection == "ASC" ? "ASC" : "DESC");

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", txtSearchName.Text.Trim());
                    cmd.Parameters.AddWithValue("@Email", txtSearchEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@Country", txtSearchCountry.Text.Trim());
                    cmd.Parameters.AddWithValue("@Course", ddlSearchCourse.SelectedValue);

                    if (DateTime.TryParse(txtSearchDate.Text, out DateTime regDate))
                        cmd.Parameters.AddWithValue("@RegDate", regDate.Date);
                    else
                        cmd.Parameters.AddWithValue("@RegDate", DBNull.Value);

                    conn.Open();
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }

        /// <summary>
        /// Whitelists sortable columns to prevent SQL injection via ORDER BY.
        /// </summary>
        private string SanitizeSortColumn(string column)
        {
            string[] allowed = { "StudentID", "FullName", "Email", "MobileNumber", "Country", "State", "District", "Course", "Semester", "RegistrationDate" };
            return Array.IndexOf(allowed, column) >= 0 ? column : "RegistrationDate";
        }

        private void BindGrid()
        {
            DataTable dt = GetFilteredData();
            gvStudents.DataSource = dt;
            gvStudents.DataBind();
        }

        #endregion

        #region Search

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gvStudents.PageIndex = 0;
            BindGrid();
        }

        protected void btnResetSearch_Click(object sender, EventArgs e)
        {
            txtSearchName.Text = "";
            txtSearchEmail.Text = "";
            txtSearchCountry.Text = "";
            ddlSearchCourse.SelectedIndex = 0;
            txtSearchDate.Text = "";
            gvStudents.PageIndex = 0;
            BindGrid();
        }

        protected void btnRefresh_Click(object sender, EventArgs e)
        {
            BindGrid();
        }

        #endregion

        #region Paging / Sorting

        protected void gvStudents_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvStudents.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gvStudents_Sorting(object sender, GridViewSortEventArgs e)
        {
            if (SortExpression == e.SortExpression)
                SortDirection = (SortDirection == "ASC") ? "DESC" : "ASC";
            else
                SortDirection = "ASC";

            SortExpression = e.SortExpression;
            BindGrid();
        }

        #endregion

        #region Row Events

        protected void gvStudents_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            // Placeholder for any future row-level formatting (alternate colors handled in CSS)
        }

        protected void gvStudents_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            try
            {
                int id = Convert.ToInt32(e.CommandArgument);

                if (e.CommandName == "DeleteStudent")
                {
                    DeleteStudent(id);
                    ShowMessage("Student record deleted successfully.", "success");
                    BindGrid();
                }
                else if (e.CommandName == "ViewStudent")
                {
                    ShowStudentDetail(id);
                }
                else if (e.CommandName == "EditStudent")
                {
                    Response.Redirect("Default.aspx?editId=" + id, false);
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Action failed: " + ex.Message, "danger");
            }
        }

        private void DeleteStudent(int id)
        {
            using (SqlConnection conn = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand("DELETE FROM Students WHERE Id = @Id", conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private void ShowStudentDetail(int id)
        {
            using (SqlConnection conn = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand("SELECT * FROM Students WHERE Id = @Id", conn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string photoPath = reader["PhotoPath"] == DBNull.Value ? "" : reader["PhotoPath"].ToString();
                        string photoSrc = string.IsNullOrEmpty(photoPath) ? "Images/default-avatar.png" : photoPath;

                        StringBuilder sb = new StringBuilder();
                        sb.Append("<div class='text-center mb-3'>");
                        sb.Append("<img src='" + photoSrc + "' alt='Student photo' class='rounded-circle' " +
                                  "style='width:110px;height:110px;object-fit:cover;border:3px solid #e9ecef;' />");
                        sb.Append("</div>");
                        sb.Append("<table class='table table-sm'>");
                        sb.Append("<tr><th>Student ID</th><td>" + reader["StudentID"] + "</td></tr>");
                        sb.Append("<tr><th>Name</th><td>" + reader["FullName"] + "</td></tr>");
                        sb.Append("<tr><th>Email</th><td>" + reader["Email"] + "</td></tr>");
                        sb.Append("<tr><th>Mobile</th><td>" + reader["MobileNumber"] + "</td></tr>");
                        sb.Append("<tr><th>Country</th><td>" + reader["Country"] + "</td></tr>");
                        sb.Append("<tr><th>State</th><td>" + reader["State"] + "</td></tr>");
                        sb.Append("<tr><th>District</th><td>" + reader["District"] + "</td></tr>");
                        sb.Append("<tr><th>Course</th><td>" + reader["Course"] + "</td></tr>");
                        sb.Append("<tr><th>Semester</th><td>" + reader["Semester"] + "</td></tr>");
                        sb.Append("<tr><th>Registered On</th><td>" + Convert.ToDateTime(reader["RegistrationDate"]).ToString("dd MMM yyyy hh:mm tt") + "</td></tr>");
                        sb.Append("</table>");

                        litStudentDetail.Text = sb.ToString();

                        ClientScript.RegisterStartupScript(this.GetType(), "showViewModal",
                            "document.addEventListener('DOMContentLoaded', function(){ new bootstrap.Modal(document.querySelector('.modal')).show(); });", true);
                    }
                }
            }
        }

        #endregion

        #region Excel Export

        protected void btnExportExcel_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = GetFilteredData();
                dt.Columns.Remove("Id");
                ExcelExporter.ExportToExcel(dt, "Students_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx", Response);
            }
            catch (Exception ex)
            {
                ShowMessage("Export failed: " + ex.Message, "danger");
            }
        }

        #endregion

        #region Helpers

        private void ShowMessage(string message, string type)
        {
            litMessage.Text =
                "<div class='alert alert-" + type + " alert-dismissible fade show' role='alert'>" +
                message + "<button type='button' class='btn-close' data-bs-dismiss='alert'></button></div>";
        }

        #endregion
    }
}