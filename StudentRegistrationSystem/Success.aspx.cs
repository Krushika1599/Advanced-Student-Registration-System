using System;
using System.Web.UI;

namespace StudentRegistrationSystem
{
    public partial class Success : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string sid = Request.QueryString["sid"];

            if (string.IsNullOrEmpty(sid))
                sid = Session["LastRegisteredStudentId"] as string;

            litStudentId.Text = !string.IsNullOrEmpty(sid) ? Server.HtmlEncode(sid) : "N/A";
        }
    }
}
