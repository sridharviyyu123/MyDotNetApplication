
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.ServiceProcess;
using System.Text;
using System.Timers;

namespace SMS1962
{
    public partial class SMSService : ServiceBase
    {
        string connectionString = "server=192.168.96.17;userid=emri;password=emri;database=animal;Convert Zero Datetime=True";
        Timer timer = new Timer();
        private WebProxy objProxy1 = null;

        public SMSService()
        {
            InitializeComponent();
        }



        //public void OnDebug()                    //use this when you want to debug (without service installation)
        //{
        //    updateData();
        //}


        private DataTable executeSelectStmt(string selectStmt)
        {
            DataTable dtSyncData = new DataTable();
            MySqlConnection connection = null;
            try
            {
                connection = new MySqlConnection(connectionString);
                connection.Open();
                MySqlDataAdapter dataAdapter = new MySqlDataAdapter();
                dataAdapter.SelectCommand = new MySqlCommand(selectStmt, connection);
                dataAdapter.Fill(dtSyncData);
                TraceService(selectStmt);
                return dtSyncData;
            }
            catch (Exception ex)
            {
                TraceService(" executeSelectStmt() " + ex.ToString() + selectStmt);
                return null;
            }
            finally
            {
                connection.Close();
            }
        }
        private void TraceService(string content)
        {
            string str = @"D:\SmsLog_1\Log.txt";
            string path1 = str.Substring(0, str.LastIndexOf("\\"));
            string path2 = str.Substring(0, str.LastIndexOf(".txt")) + "-" + DateTime.Today.ToString("yyyy-MM-dd") + ".txt";
            try
            {
                if (!Directory.Exists(path1))
                    Directory.CreateDirectory(path1);
                if (path2.Length >= Convert.ToInt32(4000000))
                {
                    path2 = str.Substring(0, str.LastIndexOf(".txt")) + "-" + "2" + ".txt";
                }
                StreamWriter streamWriter = File.AppendText(path2);
                streamWriter.WriteLine("====================" + DateTime.Now.ToLongDateString() + "  " + DateTime.Now.ToLongTimeString());
                streamWriter.WriteLine(content.ToString());
                streamWriter.Flush();
                streamWriter.Close();
            }
            
            catch (Exception ex)
            {
                traceService(ex.ToString());
            }
        }

        private void traceService(string content)
        {
            FileStream fs = new FileStream(@"D:\SmsLog\logException.txt", FileMode.OpenOrCreate, FileAccess.Write);

            //set up a streamwriter for adding text
            StreamWriter sw = new StreamWriter(fs);

            //find the end of the underlying filestream
            sw.BaseStream.Seek(0, SeekOrigin.End);


            //add the text
            sw.WriteLine(content);
            //add the text to the underlying filestream

            sw.Flush();
            //close the writer
            sw.Close();
        }

        private int executeInsertStatement(string insertStmt)
        {
            int i = 0;
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                using (MySqlCommand comm = new MySqlCommand())
                {
                    comm.Connection = conn;
                    comm.CommandText = insertStmt;
                    try
                    {
                        conn.Open();
                        i = comm.ExecuteNonQuery();
                        TraceService(insertStmt);
                        return i;
                    }
                    catch (SqlException ex)
                    {
                        TraceService(" executeInsertStatement " + ex.ToString() + insertStmt);
                        return i;
                    }
                    finally
                    {
                        conn.Close();
                    }
                }
            }
        }
        protected override void OnStart(string[] args)
        {
            TraceService("start service");
            timer.Elapsed += new ElapsedEventHandler(OnElapsedTime);
            //This statement is used to set interval to 1 minute (= 60,000 milliseconds)
            timer.Interval = 30000;
            timer.Enabled = true;
        }
        private void OnElapsedTime(object source, ElapsedEventArgs e)
        {
            updateData();
        }

        private void updateData()
        {
            DataTable dtSms = executeSelectStmt("SELECT  * FROM smsqueue  LIMIT 0,20;");
            if (dtSms.Rows.Count <= 0)
            {
                TraceService("Zero Records Found");
                return;
            }
            else
            {
                for (int i = 0; i < dtSms.Rows.Count; i++)
                {
                    SendSMS(ConfigurationManager.AppSettings["USERID"].ToString(), ConfigurationManager.AppSettings["USERPWD"].ToString(), ConfigurationManager.AppSettings["unicode"].ToString(), "91" + dtSms.Rows[i]["mobileno"].ToString(), dtSms.Rows[i]["message"].ToString(), ConfigurationManager.AppSettings["SID"].ToString());
                    deleterecord(dtSms.Rows[i]["id"].ToString());
                    TraceService(ConfigurationManager.AppSettings["USERID"].ToString() + ConfigurationManager.AppSettings["USERPWD"].ToString() + "~91" + dtSms.Rows[i]["mobileno"].ToString() + dtSms.Rows[i]["message"].ToString() + "~" + "~Y~" + "~" + ConfigurationManager.AppSettings["SID"].ToString() + "~id= " + dtSms.Rows[i]["id"].ToString());

                    //SendSMS(ConfigurationManager.AppSettings["USERID"].ToString(), ConfigurationManager.AppSettings["USERPWD"].ToString(), "91" + dtSms.Rows[i]["mobileno"].ToString(), dtSms.Rows[i]["message"].ToString(), ConfigurationManager.AppSettings["MTYPE"].ToString(), "Y", ConfigurationManager.AppSettings["SID"].ToString());
                    //deleterecord(dtSms.Rows[i]["id"].ToString());
                    //TraceService(ConfigurationManager.AppSettings["USERID"].ToString()+ ConfigurationManager.AppSettings["USERPWD"].ToString() + "~91" + dtSms.Rows[i]["mobileno"].ToString() + dtSms.Rows[i]["message"].ToString() + "~"+ ConfigurationManager.AppSettings["MTYPE"].ToString() + "~" + "~Y~" + "~"+ ConfigurationManager.AppSettings["SID"].ToString() + "~id= " + dtSms.Rows[i]["id"].ToString());
                }
            }
        }

        public void deleterecord(string id)
        {
            string constr = "server=192.168.96.17;userid=emri;password=emri;database=animal;Convert Zero Datetime=True";
            using (var con = new MySqlConnection(constr))
            using (var cmd = new MySqlCommand())
            {
                cmd.CommandText = "DELETE FROM smsqueue where id =" + id;
                cmd.Connection = con;
                con.Open();
                int numberDeleted = cmd.ExecuteNonQuery();  // all rows deleted
                con.Close();
            }
        }

        public string SendSMS(string User, string password, string unicode, string Mobile_Number, string Message, string SID)
        {
            try
            {
                string baseUrl = ConfigurationManager.AppSettings["API"].ToString();
                string encodedMessage = WebUtility.UrlEncode(Message).Replace("+", "%20");
                string postData = $"username={User}&password={password}&unicode=true&from={SID}&to={Mobile_Number}&text={encodedMessage}";

                string debugUrl = baseUrl + "?" + postData;
                TraceService("SMS URL + Parameters: " + debugUrl);  // <-- This will log full URL + params

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://pgapi.smartping.ai/fe/api/v5/send");
                request.Method = "POST";
                request.ContentType = "application/x-www-form-urlencoded";
                request.Timeout = 30000;

                using (var streamWriter = new StreamWriter(request.GetRequestStream()))
                {
                    streamWriter.Write(postData);
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    string result = reader.ReadToEnd();
                    TraceService("SMS Response: " + result);
                    return result;
                }
            }
            catch (WebException wex)
            {
                if (wex.Response != null)
                {
                    using (var reader = new StreamReader(wex.Response.GetResponseStream()))
                    {
                        string error = reader.ReadToEnd();
                        TraceService("SMS ERROR RESPONSE: " + error);
                    }
                }
                TraceService(wex.ToString());
                return wex.Message;
            }
            catch (Exception ex)
            {
                TraceService(ex.ToString());
                return ex.Message;
            }
        }


        //public string SendSMS(string User, string password, string Mobile_Number, string Message, string Mtype, string DR, string SID)
        //{


        //    System.Object stringpost = "User=" + User + "&passwd=" + password + "&mobilenumber=" + Mobile_Number + "&message=" + Message + "&MType=" + Mtype + "&DR=" + DR + "&SID=" + SID;

        //    HttpWebRequest objWebRequest = null;
        //    HttpWebResponse objWebResponse = null;
        //    StreamWriter objStreamWriter = null;
        //    StreamReader objStreamReader = null;

        //    try
        //    {
        //        string stringResult = null;

        //        objWebRequest = (HttpWebRequest)WebRequest.Create(ConfigurationManager.AppSettings["API"].ToString());
        //        objWebRequest.Method = "POST";

        //        if ((objProxy1 != null))
        //        {
        //            objWebRequest.Proxy = objProxy1;
        //        }


        //        objWebRequest.ContentType = "application/x-www-form-urlencoded";

        //        objStreamWriter = new StreamWriter(objWebRequest.GetRequestStream());
        //        objStreamWriter.Write(stringpost);
        //        objStreamWriter.Flush();
        //        objStreamWriter.Close();

        //        objWebResponse = (HttpWebResponse)objWebRequest.GetResponse();
        //        objStreamReader = new StreamReader(objWebResponse.GetResponseStream());

        //        stringResult = objStreamReader.ReadToEnd();
        //        TraceService(stringpost + "~~~~~" + stringResult + "~~~" + "Sms Sent");

        //        objStreamReader.Close();
        //        return (stringResult);
        //    }
        //    catch (Exception ex)
        //    {
        //        TraceService(ex.ToString() + "~~~" + "Exception in sms sending functionality");
        //        return (ex.Message);
        //    }
        //    finally
        //    {

        //        if ((objStreamWriter != null))
        //        {
        //            objStreamWriter.Close();
        //        }
        //        if ((objStreamReader != null))
        //        {
        //            objStreamReader.Close();
        //        }
        //        objWebRequest = null;
        //        objWebResponse = null;
        //        objProxy1 = null;
        //    }
        //}
        protected override void OnStop()
        {
            timer.Enabled = false;
            TraceService("stopping service");
        }
    }
}
