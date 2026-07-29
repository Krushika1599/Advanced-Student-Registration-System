using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;

namespace StudentRegistrationSystem.Helpers
{
    /// <summary>
    /// Generates a unique, sequential Student ID in the format STUyyyy000001
    /// </summary>
    public static class StudentIdGenerator
    {
        #region Generate

        public static string GenerateStudentId()
        {
            string connStr = ConfigurationManager.ConnectionStrings["StudentRegistrationDB"].ConnectionString;
            int nextSeq = 1;
            string year = DateTime.Now.Year.ToString();

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string query = @"SELECT COUNT(*) FROM Students WHERE StudentID LIKE @Prefix + '%'";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Prefix", "STU" + year);
                        object result = cmd.ExecuteScalar();
                        int existingCount = (result != null) ? Convert.ToInt32(result) : 0;
                        nextSeq = existingCount + 1;
                    }
                }
            }
            catch
            {
                // Fallback: use timestamp based sequence if DB is unreachable
                nextSeq = int.Parse(DateTime.Now.ToString("HHmmss"));
            }

            return "STU" + year + nextSeq.ToString("D6");
        }

        #endregion
    }
}
