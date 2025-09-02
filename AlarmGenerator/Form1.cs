using AlarmGenerator.BO;
using AlarmGenerator.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace AlarmGenerator
{
    public partial class Form1 : Form
    {
        // declare database connection
        string GpsConStr = ConfigurationManager.ConnectionStrings["GpsDbConStr"].ConnectionString;
        string SmsDbConStr = ConfigurationManager.ConnectionStrings["SmsDbConStr"].ConnectionString;
        string SMSServer = ConfigurationManager.ConnectionStrings["SMSServer"].ConnectionString;

        // Alam SMS
        string smsSetting = ConfigurationManager.AppSettings["smsSetting"];
        SendSMS alarmSms;

        public Form1()
        {
            InitializeComponent();
            if (smsSetting == "1")
            {
                alarmSms = SendSMS.Limited;
            }
            else if (smsSetting == "2")
            {
                alarmSms = SendSMS.Unlimited;
            }
        }

        private async void btnPlay_Click(object sender, EventArgs e)
        {
            // get user who are getting sms
            var oCars = Car.Get();
            
            // fcm user
            var oFcm_User = new Fcm_User();
            var oFcm_Users = oFcm_User.Get(GpsConStr);

            // query in Table_TrackLast
            foreach (Car oCar in oCars)
            {
                Car sendableTeid = new Car();
                SqlConnection con3 = new SqlConnection();
                SqlCommand cmd3 = new SqlCommand();
                SqlDataReader reader3;
                con3 = new SqlConnection(GpsConStr);
                cmd3.Connection = con3;
                con3.Open();
                cmd3.CommandText = "SELECT [nCarState],[nTEState],[nAlarmState],[dbLat],[dbLon] FROM [Table_TrackLast] WHERE [strTEID] = '" + oCar.strTEID + "'";
                reader3 = cmd3.ExecuteReader();
                reader3.Read();
                if (reader3.HasRows)
                {
                    int nSMSNoticeState = oCar.nSMSNoticeState;

                    // user requirement: fench alarm
                    if (GetBit(nSMSNoticeState, 1))
                    {

                    }

                    // user requirement: main power off = 2 in Table_Alarm
                    if (GetBit(nSMSNoticeState, 2))
                    {
                        // check: Main Power Off is true in Table_TrackLast & flag on in Table_Alarm
                        if (CheckFlag(oCar.strTEID, Table_Alarm.Flag_MainPowerOff) && GetBit(reader3.GetInt32(2), 3))
                        {
                            var geoLocation = await GetGeoLocation(reader3.GetValue(3).ToString(), reader3.GetValue(4).ToString());
                            string shortMsg = "MAIN POWER OFF";
                            string bodyMsg = "Car: " + oCar.strCarNum + ", " + shortMsg + " is removed at: " + geoLocation; 

                            if (oCar.NoticeType == NoticeType.SMS || oCar.NoticeType == NoticeType.FCM || oCar.NoticeType == NoticeType.SMS_FCM)
                            {
                                if (alarmSms == SendSMS.Limited) { }
                                else // unlimited Alarm SMS
                                {
                                    if (string.IsNullOrWhiteSpace(oCar.strSmsNoticeTel2))
                                    {
                                        SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                    }
                                    else
                                    {
                                        SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                        SendSms(oCar.strSmsNoticeTel2, bodyMsg);
                                    }
                                }

                                var fcmIDs = oFcm_Users.Where(fu => fu.strTEID == oCar.strTEID).ToList();
                                foreach (var fcmID in fcmIDs)
                                {
                                    //bodyMsg = "" + shortMsg + " at: " + geoLocation;   
                                    string str = await SendToFirebase(fcmID.DeviceID, shortMsg, oCar.strCarNum, shortMsg, oCar.strCarNum, bodyMsg
                                        , oCar.strTEID, fcmID.strUser);
                                }

                                UpdateFlag(Table_Alarm.Flag_MainPowerOff, oCar.strTEID, FlagSMS.Off);

                            }

                        }

                        // check: Main Power Off is false in Table_TrackLast
                        if (!GetBit(reader3.GetInt32(2), 3))
                        {
                            UpdateFlag(Table_Alarm.Flag_MainPowerOff, oCar.strTEID, FlagSMS.On);
                        }

                    }

                    // user requirement: door open = 3 in Table_Alarm
                    if (GetBit(nSMSNoticeState, 3))
                    {

                    }

                    // user requirement: ac on = 4 in Table_Alarm
                    if (GetBit(nSMSNoticeState, 4))
                    {
                        // check: AC on is true in Table_TrackLast & flag on
                        if (CheckFlag(oCar.strTEID, Table_Alarm.Flag_AcOn) && GetBit(reader3.GetInt32(0), 3))
                        {
                            var geoLocation = await GetGeoLocation(reader3.GetValue(3).ToString(), reader3.GetValue(4).ToString());
                            string shortMsg = "AC on";
                            string bodyMsg = "Car: " + oCar.strCarNum + ", " + shortMsg + " on at: " + geoLocation;

                            if (oCar.NoticeType == NoticeType.SMS || oCar.NoticeType == NoticeType.FCM || oCar.NoticeType == NoticeType.SMS_FCM)
                            {
                                if (string.IsNullOrWhiteSpace(oCar.strSmsNoticeTel2))
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                }
                                else
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                    SendSms(oCar.strSmsNoticeTel2, bodyMsg);
                                }

                                var fcmIDs = oFcm_Users.Where(fu => fu.strTEID == oCar.strTEID).ToList();
                                foreach (var fcmID in fcmIDs)
                                {
                                    //bodyMsg = "" + shortMsg + " at: " + geoLocation;
                                    string str = await SendToFirebase(fcmID.DeviceID, shortMsg, oCar.strCarNum, shortMsg, oCar.strCarNum, bodyMsg
                                        , oCar.strTEID, fcmID.strUser);
                                }

                                UpdateFlag(Table_Alarm.Flag_AcOn, oCar.strTEID, FlagSMS.Off);

                            }
                            
                        }

                        // check: AC on is false in Table_TrackLast
                        if (!GetBit(reader3.GetInt32(0), 3))
                        {
                            UpdateFlag(Table_Alarm.Flag_AcOn, oCar.strTEID, FlagSMS.On);
                        }
                    }

                    // user requirement: engine on = 5 in Table_Alarm
                    if (GetBit(nSMSNoticeState, 5))
                    {
                        // check: Engine on is true in Table_TrackLast & flag on
                        if (CheckFlag(oCar.strTEID, Table_Alarm.Flag_EngineOn) && GetBit(reader3.GetInt32(0), 7))
                        {
                            var geoLocation = await GetGeoLocation(reader3.GetValue(3).ToString(), reader3.GetValue(4).ToString());
                            string shortMsg = "Engine on";
                            string bodyMsg = "Car: " + oCar.strCarNum + ", " + shortMsg + " at: " + geoLocation;

                            if (oCar.NoticeType == NoticeType.SMS || oCar.NoticeType == NoticeType.FCM || oCar.NoticeType == NoticeType.SMS_FCM)
                            {
                                if (string.IsNullOrWhiteSpace(oCar.strSmsNoticeTel2))
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                }
                                else
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                    SendSms(oCar.strSmsNoticeTel2, bodyMsg);
                                }

                                var fcmIDs = oFcm_Users.Where(fu => fu.strTEID == oCar.strTEID).ToList();
                                foreach (var fcmID in fcmIDs)
                                {
                                    //bodyMsg = "" + shortMsg + " at: " + geoLocation;
                                    string str = await SendToFirebase(fcmID.DeviceID, shortMsg, oCar.strCarNum, shortMsg, oCar.strCarNum, bodyMsg
                                        , oCar.strTEID, fcmID.strUser);
                                }

                                UpdateFlag(Table_Alarm.Flag_EngineOn, oCar.strTEID, FlagSMS.Off);
                            }

                        }
                        
                        // check: Engine on is false in Table_TrackLast & flag on
                        if (!GetBit(reader3.GetInt32(0), 7))
                        {
                            UpdateFlag(Table_Alarm.Flag_EngineOn, oCar.strTEID, FlagSMS.On);
                        }
                    }

                    // user requirement: engine off = 5 is false in Table_Alarm
                    if (!GetBit(nSMSNoticeState, 5))
                    {
                        // check: Engine on is true in Table_TrackLast & flag on
                        if (CheckFlag(oCar.strTEID, Table_Alarm.Flag_EngineOff) && !GetBit(reader3.GetInt32(0), 7))
                        {
                            var geoLocation = await GetGeoLocation(reader3.GetValue(3).ToString(), reader3.GetValue(4).ToString());
                            string shortMsg = "Engine off";
                            string bodyMsg = "Car: " + oCar.strCarNum + ", " + shortMsg + " at: " + geoLocation;

                            if (oCar.NoticeType == NoticeType.SMS || oCar.NoticeType == NoticeType.FCM || oCar.NoticeType == NoticeType.SMS_FCM)
                            {
                                if (string.IsNullOrWhiteSpace(oCar.strSmsNoticeTel2))
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                }
                                else
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                    SendSms(oCar.strSmsNoticeTel2, bodyMsg);
                                }

                                var fcmIDs = oFcm_Users.Where(fu => fu.strTEID == oCar.strTEID).ToList();
                                foreach (var fcmID in fcmIDs)
                                {
                                    //bodyMsg = "" + shortMsg + " at: " + geoLocation;
                                    string str = await SendToFirebase(fcmID.DeviceID, shortMsg, oCar.strCarNum, shortMsg, oCar.strCarNum, bodyMsg
                                        , oCar.strTEID, fcmID.strUser);
                                }

                                UpdateFlag(Table_Alarm.Flag_EngineOff, oCar.strTEID, FlagSMS.Off);
                            }

                        }
                        //

                        // check: Engine on is false in Table_TrackLast & flag on
                        if (!GetBit(reader3.GetInt32(0), 7))
                        {
                            UpdateFlag(Table_Alarm.Flag_EngineOn, oCar.strTEID, FlagSMS.On);
                        }
                    }

                    // user requirement: over speed = 6 in Table_Alarm
                    if (GetBit(nSMSNoticeState, 6))
                    {
                        // check: Over speed is true in Table_TrackLast & flag on
                        if (CheckFlag(oCar.strTEID, Table_Alarm.Flag_OverSpeed) && GetBit(reader3.GetInt32(2), 6))
                        {
                            // check engine status
                            string engineOnOff = "Engine off";
                            if (GetBit(reader3.GetInt32(0), 7)) // if true engine on
                            {
                                engineOnOff = "Engine on";
                            }

                            var geoLocation = await GetGeoLocation(reader3.GetValue(3).ToString(), reader3.GetValue(4).ToString());
                            string shortMsg = engineOnOff;
                            string bodyMsg = "Car: " + oCar.strCarNum + ", " + shortMsg + " speed over " + TrackLastByStrTEID(oCar.strTEID, 6) + " km/h at: " + geoLocation;

                            if (oCar.NoticeType == NoticeType.SMS || oCar.NoticeType == NoticeType.FCM || oCar.NoticeType == NoticeType.SMS_FCM)
                            {
                                if (alarmSms == SendSMS.Limited) { }
                                else // unlimited Alarm SMS
                                {
                                    if (string.IsNullOrWhiteSpace(oCar.strSmsNoticeTel2))
                                    {
                                        SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                    }
                                    else
                                    {
                                        SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                        SendSms(oCar.strSmsNoticeTel2, bodyMsg);
                                    }
                                }

                                var fcmIDs = oFcm_Users.Where(fu => fu.strTEID == oCar.strTEID).ToList();
                                foreach (var fcmID in fcmIDs)
                                {
                                    //bodyMsg = "" + shortMsg + " at: " + geoLocation;   
                                    string str = await SendToFirebase(fcmID.DeviceID, shortMsg, oCar.strCarNum, shortMsg, oCar.strCarNum, bodyMsg
                                        ,oCar.strTEID , fcmID.strUser);
                                }
                            }

                            UpdateFlag(Table_Alarm.Flag_OverSpeed, oCar.strTEID, FlagSMS.Off);

                        }

                        // check: Over speed is false in Table_TrackLast & flag on
                        if (!GetBit(reader3.GetInt32(2), 6))
                        {
                            UpdateFlag(Table_Alarm.Flag_OverSpeed, oCar.strTEID, FlagSMS.On);
                        }

                    }

                    // user requirement: emergency sos = 7 in Table_Alarm
                    if (GetBit(nSMSNoticeState, 7))
                    {
                        // check: Emergency(SOS) is true in Table_TrackLast & flag on
                        if (CheckFlag(oCar.strTEID, Table_Alarm.Flag_Sos) && GetBit(reader3.GetInt32(2), 7))
                        {
                            var geoLocation = await GetGeoLocation(reader3.GetValue(3).ToString(), reader3.GetValue(4).ToString());
                            string shortMsg = "Emergeny alarm!";
                            string bodyMsg = "Car: " + oCar.strCarNum + ", " + shortMsg + " at: " + geoLocation;

                            if (oCar.NoticeType == NoticeType.SMS || oCar.NoticeType == NoticeType.FCM || oCar.NoticeType == NoticeType.SMS_FCM)
                            {
                                //BalanceUpdate balanceUpdate = UpdateSmsBalance(Table_Alarm.Flag_Sos, oCar.strTEID, BalanceCondition.MoreThanZero);
                                //if (balanceUpdate == BalanceUpdate.Success) { }

                                if (string.IsNullOrWhiteSpace(oCar.strSmsNoticeTel2))
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                }
                                else
                                {
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                    SendSms(oCar.strSmsNoticeTel, bodyMsg);
                                }

                                // if Balance SMS is 0  // need to modify
                                //balanceUpdate = UpdateSmsBalance(Table_Alarm.Flag_Sos, oCar.strTEID, BalanceCondition.ZeroBalance);
                                //if (balanceUpdate == BalanceUpdate.Success)
                                //{
                                //    SendSms(oCar.strSmsNoticeTel, "Dear client, your SMS balance is 0. for recharge SMS contact with Akash Billing Center.");
                                //}

                                var fcmIDs = oFcm_Users.Where(fu => fu.strTEID == oCar.strTEID).ToList();
                                foreach (var fcmID in fcmIDs)
                                {
                                    //bodyMsg = "" + shortMsg + " at: " + geoLocation;
                                    string str = await SendToFirebase(fcmID.DeviceID, shortMsg, oCar.strCarNum, shortMsg, oCar.strCarNum, bodyMsg
                                                                , oCar.strTEID, fcmID.strTEID);
                                }

                                UpdateFlag(Table_Alarm.Flag_Sos, oCar.strTEID, FlagSMS.Off);
                            }

                        }

                        // check: Emergency(SOS) is false in Table_TrackLast
                        if (!GetBit(reader3.GetInt32(2), 7))
                        {
                            UpdateFlag(Table_Alarm.Flag_Sos, oCar.strTEID, FlagSMS.On);
                        }

                    }
                    
                }
                reader3.Close();
                cmd3.Dispose();
                con3.Close();
            }

        }

        void wc_DownloadStringCompleted(object sender, DownloadStringCompletedEventArgs e)
        {
            string text = e.Result;
            // … do something with result
        }

        private async Task<string> GetGeoLocation(string Latitude, string Longitude)
        {
            string myAddress0 = string.Empty;
            string myAddress1 = string.Empty;
            string result = string.Empty;
            string urlAkash = string.Empty;
            string urlOpenstreet = string.Empty;

            //WebClient wc = new WebClient();
            //wc.Encoding = System.Text.Encoding.UTF8;
            WebClient wc = new WebClientWithTimeout();
            wc.Encoding = Encoding.UTF8;
            
            try
            {
                urlAkash = "http://map.akash.vip/nominatim/reverse?format=xml&lat=" + Latitude + "&lon=" + Longitude + "&addressdetails=1";
                result = await wc.DownloadStringTaskAsync(urlAkash);
            }
            catch
            {
                try
                {
                    urlOpenstreet = "https://nominatim.openstreetmap.org/reverse?format=xml&lat=" + Latitude + "&lon=" + Longitude + "&addressdetails=1";
                    result = await wc.DownloadStringTaskAsync(urlOpenstreet);
                }
                catch
                {
                    result = "Bangladesh";
                    //MessageBox.Show("error!! 363", "Map");
                }
            }

            var address = ""; // return variable
            //parse data from XML doc
            try
            {
                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(result);
                //Get and display the last item node.
                XmlElement root = xmlDoc.DocumentElement;
                XmlNodeList nodeList;
                nodeList = root.GetElementsByTagName("result");
                address = nodeList.Item(0).InnerXml;
                if (nodeList.Count > 0)
                {
                    address = nodeList.Item(0).InnerXml;
                }
            }
            catch { address = "Bangladesh";
                //MessageBox.Show("error!! 383", "Map");
            }

            return address;
        }

        private string GetGeoLocationOLD(string Latitude, string Longitude)
        {
            string myAddress0 = string.Empty;
            string myAddress1 = string.Empty;
            WebClient wc = new WebClient();
            string result = string.Empty;
            try
            {
                result = wc.DownloadString("http://maps.googleapis.com/maps/api/geocode/xml?latlng=" + Latitude + "," + Longitude + "&sensor=false");
            }
            catch
            {
                //MessageBox.Show("google location 401", "Location");
                return string.Empty;
            }
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(result);
            int nodes = xmlDoc.SelectNodes("/GeocodeResponse/result/formatted_address").Count;
            nodes = nodes - 2;

            //Get and display the last item node.
            XmlElement root = xmlDoc.DocumentElement;
            XmlNodeList nodeList;
            nodeList = root.GetElementsByTagName("formatted_address");
            string address;
            string addresses = string.Empty;
            for (int i = 0; i < nodes; i++)
            {
                address = nodeList.Item(i).InnerXml;
                if (i < 1)
                {
                    addresses = address.Split(',')[0];
                }
                else
                {
                    addresses += ", " + address.Split(',')[0];
                }
            }
            return addresses;
        }

        private string TrackLastByStrTEID(string strTEID, int index)
        {
            string result = "N/A";
            SqlConnection con3 = new SqlConnection();
            SqlCommand cmd3 = new SqlCommand();
            SqlDataReader reader3;
            con3 = new SqlConnection(GpsConStr);
            cmd3.Connection = con3;
            con3.Open();
            cmd3.CommandText = "SELECT [nID],[strTEID],[nTime],[dbLon],[dbLat],[nDirection],[nSpeed],[nGSMSignal],[nGPSSignal],[nFuel],[nMileage],[nTemp],[nCarState],[nTEState],[nAlarmState] FROM [Table_TrackLast]"
                + " WHERE [strTEID] = '" + strTEID + "'";
            reader3 = cmd3.ExecuteReader();
            reader3.Read();
            if (reader3.HasRows)
            {
                result = reader3.GetValue(index).ToString();
            }
            reader3.Close();
            cmd3.Dispose();
            con3.Close();

            return result;
        }

        bool CheckFlag(string strTEID, Table_Alarm table_Alarm)
        {
            bool bFlag = false;
            int index = Convert.ToInt32(table_Alarm);
            string q = "SELECT [strTEID],[strSmsNoticeTel],[nSMSNoticeState],[BalanceSms],[Flag_MainPowerOff],[Flag_OverSpeed],[Flag_GeoFence],[Flag_Sos],[Flag_EngineOn],[Flag_EngineOff],[Flag_AcOn],[Flag_AcOff] FROM [Table_Alarm] WHERE [strTEID] = '" + strTEID + "'";
            SqlConnection con3 = new SqlConnection();
            SqlCommand cmd3 = new SqlCommand();
            SqlDataReader reader3;
            con3 = new SqlConnection(GpsConStr);
            cmd3.Connection = con3;
            con3.Open();
            cmd3.CommandText = q;
            reader3 = cmd3.ExecuteReader();
            reader3.Read();
            if (reader3.HasRows)
            {
                bFlag = reader3.GetBoolean(index);
            }
            reader3.Close();
            cmd3.Dispose();
            con3.Close();

            return bFlag;
        }

        private bool SendSms(string mobile, string message)
        {
            message = "Alarm! " + DateTime.Now.ToString("h:mm tt, dd-MMM-yyyy ") + ", " + message;

            // send sms via SmsDb.SendFlag
            /*SqlConnection con2 = new SqlConnection();
            SqlCommand cmd2 = new SqlCommand();
            con2 = new SqlConnection(SmsDbConStr);
            cmd2.Connection = con2;
            con2.Open();
            cmd2.CommandText = "INSERT INTO [SendFlag](receipent_number, message_body, flag, date_time, uid) VALUES(@receipent_number, @message_body, @flag, @date_time, @uid)";
            cmd2.Parameters.Add(new SqlParameter("receipent_number", mobile));
            cmd2.Parameters.Add(new SqlParameter("message_body", message));
            cmd2.Parameters.Add(new SqlParameter("flag", 1));
            cmd2.Parameters.Add(new SqlParameter("date_time", DateTime.Now));
            cmd2.Parameters.Add(new SqlParameter("uid", "alertserve"));
            cmd2.ExecuteNonQuery();
            cmd2.Dispose();
            con2.Close();*/

            // send sms via SMSServer.MessageOut
            SqlConnection con2 = new SqlConnection();
            SqlCommand cmd2 = new SqlCommand();
            con2 = new SqlConnection(SMSServer);
            cmd2.Connection = con2;
            con2.Open();
            cmd2.CommandText = "INSERT INTO [MessageOut](MessageTo, MessageFrom, MessageText) VALUES(@MessageTo, @MessageFrom, @MessageText)";
            cmd2.Parameters.Add(new SqlParameter("MessageTo", mobile));
            cmd2.Parameters.Add(new SqlParameter("MessageFrom", "alertserve"));
            cmd2.Parameters.Add(new SqlParameter("MessageText", message));
            cmd2.ExecuteNonQuery();
            cmd2.Dispose();
            con2.Close();

            return false;
        }

        private int UpdateFlag(Table_Alarm columnName, string strTEID, FlagSMS flagSms)
        {
            int nBalanceSms = 0;
            string query = "";
            bool flag = Convert.ToBoolean(flagSms);
            query = "UPDATE Table_Alarm SET " + columnName + " = @param WHERE [strTEID] = @strTEID";

            SqlConnection con2 = new SqlConnection();
            SqlCommand cmd2 = new SqlCommand();
            con2 = new SqlConnection(GpsConStr);
            cmd2.Connection = con2;
            con2.Open();
            cmd2.CommandText = query;
            cmd2.Parameters.Add(new SqlParameter("param", flag));
            cmd2.Parameters.Add(new SqlParameter("strTEID", strTEID));
            nBalanceSms = cmd2.ExecuteNonQuery();
            cmd2.Dispose();
            con2.Close();

            return nBalanceSms;
        }

        private BalanceUpdate UpdateSmsBalance(Table_Alarm columnName, string strTEID, BalanceCondition balanceCondition)
        {
            BalanceUpdate balanceUpdate = BalanceUpdate.Fail;
            int nBalanceStatus;
            string query = "";
            if (balanceCondition == BalanceCondition.MoreThanZero)
            {
                query = "UPDATE Table_Alarm SET [BalanceSms] = [BalanceSms] - 1 WHERE [strTEID] = @strTEID  AND BalanceSms > 0";
            }
            else if (balanceCondition == BalanceCondition.ZeroBalance)
            {
                query = "UPDATE Table_Alarm SET [BalanceSms] = [BalanceSms] - 1 WHERE [strTEID] = @strTEID  AND BalanceSms = 0";
            }

            SqlConnection con2 = new SqlConnection();
            SqlCommand cmd2 = new SqlCommand();
            con2 = new SqlConnection(GpsConStr);
            cmd2.Connection = con2;
            con2.Open();
            cmd2.CommandText = query;
            cmd2.Parameters.Add(new SqlParameter("strTEID", strTEID));
            nBalanceStatus = cmd2.ExecuteNonQuery();
            cmd2.Dispose();
            con2.Close();

            if (nBalanceStatus > 0)
            {
                balanceUpdate = BalanceUpdate.Success;
            }

            return balanceUpdate;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Stop();
            btnPlay.PerformClick();
            timer1.Start();
        }

        bool GetBit(Int32 b, int bitNumber)
        {
            return (b & (1 << bitNumber)) != 0;
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string loca = await GetGeoLocation(txtLat.Text.Trim(), txtLon.Text.Trim());
            MessageBox.Show(loca);
        }

        //SendNotificationFromFirebaseCloud
        static async Task<String> SendToFirebase(string to
            , string ShortDesc
            , string IncidentNo
            , string Description
            , string title
            , string text
            , string strTEID
            , string strUser)
        {
            //cowntgz1BPo:APA91bHQsYVpwRW-lsAg9kvsa7C9f9hcBCCQv7XKcTD4h50wWVp8MaoQyIt5NRyde3SGf1k9N0OsaBSkpcTcQOyqu98KLRO0xnSSmMkYIbN7zZkc4J67EWHad6hMdYnHEyMKlXOeEUo4
            var result = "-1";
            var webAddr = "https://fcm.googleapis.com/fcm/send";

            try
            {
                var httpWebRequest = (HttpWebRequest)WebRequest.Create(webAddr);
                httpWebRequest.ContentType = "application/json";
                httpWebRequest.Headers.Add(HttpRequestHeader.Authorization, "key=AAAAiFkQFfU:APA91bHBu4XNp8udWzDIxj25i1Jv2iQ2iPEWEN1O_zuRa_ZvIkXGQfMU_n1oqU0oHgXyxngEVFiquTu0xQr9U9IqDHQsKb1AHYChZ8yf4MSFTXeD0Sjd3pmRUaBjG2GnbxoPR7mj1N3R");
                httpWebRequest.Method = "POST";
                using (var streamWriter = new System.IO.StreamWriter(httpWebRequest.GetRequestStream()))
                {
                    string strNJson = @"{
                    ""to"": """ + to + @""",
                    ""data"": {
                        ""ShortDesc"": """ + ShortDesc + @""",
                        ""IncidentNo"": """ + IncidentNo + @""",
                        ""Description"": """ + Description + @"""
                          },
                          ""notification"": {
                                        ""title"": """ + title + @""",
                            ""text"": """ + text + @""",
                        ""sound"":""default""
                          }
                                }";
                    streamWriter.Write(strNJson);
                    streamWriter.Flush();
                }

                //var httpResponse = (HttpWebResponse)httpWebRequest.GetResponse();
                var httpResponse = await httpWebRequest.GetResponseAsync();
                using (var streamReader = new System.IO.StreamReader(httpResponse.GetResponseStream()))
                {
                    result = await streamReader.ReadToEndAsync();
                }

                // add a log in database
                SendFcmMsgOut(to, ShortDesc, IncidentNo, Description, title, text, strTEID, strUser);

            }
            catch {
                //MessageBox.Show("error!! 626", "Fireabase");
            }
            return result;
        }

        static bool SendFcmMsgOut(string to
            , string ShortDesc
            , string IncidentNo
            , string Description
            , string title
            , string text
            , string strTEID
            , string strUser)
        {
            string insert = @"INSERT INTO [Fcm_UserMsgOut]
                       ([strTEID]
                       ,[strUser]
                       ,[Message]
                       ,[MessageTime])
                 VALUES
                       ('" + strTEID + @"'
                       ,'" + strUser + @"'
                       ,N'Car: " + title + @" " + text + @"'
                       ,'" + DateTime.Now + "')";
            var db = new Services.MsSqlService();
            var isSaved = db.Set("GpsDbConStr", insert);
            return isSaved;
        }

    }
}
