using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using TamirimCepte.Models;

namespace TamirimCepte.Services
{
    /// <summary>ASMX servisi için hafif SOAP istemcisi. Oturum anahtarı her istekte X-Auth-Token başlığıyla gönderilir.</summary>
    public sealed class ServiceClient
    {
        // Servisteki [WebService(Namespace = "...")] değeriyle birebir aynı olmalıdır.
        private const string DefaultServiceNamespace = "https://cihazservis.local/webservice/";

        public string ServiceUrl { get; private set; }
        public string ServiceNamespace { get; private set; }

        /// <summary>Giriş sonrası alınan oturum anahtarı (uygulama genelinde tek).</summary>
        public static string SessionToken { get; private set; }

        static ServiceClient()
        {
            // .NET Framework 4.5.2 varsayılan olarak TLS 1.2'yi açmaz; HTTPS servis için gereklidir.
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (NotSupportedException) { }
        }

        public ServiceClient()
        {
            ServiceUrl = (ConfigurationManager.AppSettings["ServiceUrl"] ?? "").Trim();
            var ns = (ConfigurationManager.AppSettings["ServiceNamespace"] ?? "").Trim();
            ServiceNamespace = string.IsNullOrEmpty(ns) ? DefaultServiceNamespace : ns;
        }

        // ------------------------------------------------------------------
        //  Giriş / kayıt / oturum
        // ------------------------------------------------------------------
        public async Task<LoginResult> LoginAsync(string userName, string password)
        {
            if (string.IsNullOrWhiteSpace(ServiceUrl))
                return new LoginResult { Success = false, Message = "App.config içindeki ServiceUrl ayarlanmamış." };
            SessionToken = null;
            try
            {
                var xml = await PostSoapAsync("Login", "<userName>" + XmlEscape(userName) + "</userName><password>" + XmlEscape(password) + "</password>");
                var result = ParseLoginResponse(xml);
                if (result.Success && !string.IsNullOrEmpty(result.Token)) SessionToken = result.Token;
                return result;
            }
            catch (WebException ex)
            {
                return new LoginResult { Success = false, Message = "Servise bağlanılamadı veya Login metodu bulunamadı. " + await DescribeAsync(ex) };
            }
            catch (Exception ex)
            {
                return new LoginResult { Success = false, Message = "Giriş isteği tamamlanamadı: " + ex.Message };
            }
        }

        public async Task<RegisterResult> RegisterAsync(string userName, string fullName, string email, string phone, string password)
        {
            if (string.IsNullOrWhiteSpace(ServiceUrl))
                return new RegisterResult { Success = false, Message = "App.config içindeki ServiceUrl ayarlanmamış." };
            try
            {
                var body = "<userName>" + XmlEscape(userName) + "</userName><fullName>" + XmlEscape(fullName) + "</fullName>" +
                           "<email>" + XmlEscape(email) + "</email><phone>" + XmlEscape(phone) + "</phone><password>" + XmlEscape(password) + "</password>";
                var xml = await PostSoapAsync("Register", body);
                return ParseRegisterResponse(xml);
            }
            catch (WebException ex)
            {
                return new RegisterResult { Success = false, Message = "Servise bağlanılamadı veya Register metodu bulunamadı. " + await DescribeAsync(ex) };
            }
            catch (Exception ex)
            {
                return new RegisterResult { Success = false, Message = "Kayıt isteği tamamlanamadı: " + ex.Message };
            }
        }

        public Task<ApiResult> RegisterDealerAsync(string userName, string fullName, string email, string phone, string password, string businessName, string address)
        {
            return CallAsync("RegisterDealer", "userName", userName, "fullName", fullName, "email", email, "phone", phone, "password", password, "businessName", businessName, "address", address);
        }

        public async Task<ApiResult> LogoutAsync()
        {
            if (string.IsNullOrEmpty(SessionToken)) return new ApiResult { Success = true };
            var result = await CallAsync("Logout");
            SessionToken = null;
            return result;
        }

        public Task<ApiResult> ChangePasswordAsync(string currentPassword, string newPassword)
        {
            return CallAsync("ChangePassword", "currentPassword", currentPassword, "newPassword", newPassword);
        }

        // ------------------------------------------------------------------
        //  Müşteri / bayi / yönetici metodları
        // ------------------------------------------------------------------
        public Task<ListResult> GetCustomerTicketsAsync(int customerUserId) { return QueryAsync("GetCustomerTickets", "customerUserId", Inv(customerUserId)); }
        public Task<ListResult> GetTicketHistoryAsync(int ticketId) { return QueryAsync("GetTicketHistory", "ticketId", Inv(ticketId)); }
        public Task<ListResult> GetBranchTicketsAsync() { return QueryAsync("GetBranchTickets"); }
        public Task<ListResult> GetBranchCustomersAsync() { return QueryAsync("GetBranchCustomers"); }
        public Task<ListResult> GetCustomerDevicesAsync(int customerUserId) { return QueryAsync("GetCustomerDevices", "customerUserId", Inv(customerUserId)); }
        public Task<ListResult> AdminGetUsersAsync() { return QueryAsync("AdminGetUsers"); }

        public Task<ApiResult> AddCustomerAsync(string fullName, string email, string phone)
        {
            return CallAsync("AddCustomer", "fullName", fullName, "email", email, "phone", phone);
        }

        public Task<ApiResult> AddDeviceAsync(int customerUserId, string deviceType, string brand, string model, string serialNumber, string imei)
        {
            return CallAsync("AddDevice", "customerUserId", Inv(customerUserId), "deviceType", deviceType, "brand", brand, "model", model, "serialNumber", serialNumber, "imei", imei);
        }

        public Task<ApiResult> CreateTicketAsync(int deviceId, string problemDescription, DateTime? estimatedDeliveryAt)
        {
            return CallAsync("CreateTicket", "deviceId", Inv(deviceId), "problemDescription", problemDescription, "estimatedDeliveryAt", Iso(estimatedDeliveryAt));
        }

        public Task<ApiResult> UpdateTicketStatusAsync(int ticketId, string newStatus, int progressPercent, decimal laborCost, decimal partsCost, DateTime? estimatedDeliveryAt, string technicianNotes)
        {
            return CallAsync("UpdateTicketStatus", "ticketId", Inv(ticketId), "newStatus", newStatus, "progressPercent", Inv(progressPercent),
                "laborCost", laborCost.ToString("0.00", CultureInfo.InvariantCulture), "partsCost", partsCost.ToString("0.00", CultureInfo.InvariantCulture),
                "estimatedDeliveryAt", Iso(estimatedDeliveryAt), "technicianNotes", technicianNotes);
        }

        public Task<ApiResult> AdminSetUserActiveAsync(int userId, bool isActive)
        {
            return CallAsync("AdminSetUserActive", "userId", Inv(userId), "isActive", isActive ? "true" : "false");
        }

        public Task<ApiResult> AdminResetPasswordAsync(int userId) { return CallAsync("AdminResetPassword", "userId", Inv(userId)); }

        // ------------------------------------------------------------------
        //  Genel çağrı katmanı
        // ------------------------------------------------------------------
        private sealed class Outcome
        {
            public XmlDocument Doc;
            public string Error;
            public bool Expired;
        }

        /// <summary>args: ad, değer, ad, değer ... (değer null ise alan hiç gönderilmez).</summary>
        public async Task<ApiResult> CallAsync(string method, params string[] args)
        {
            var o = await SendAsync(method, args);
            if (o.Doc == null) return new ApiResult { Success = false, Message = o.Error, SessionExpired = o.Expired };
            var node = o.Doc.SelectSingleNode("//*[local-name()='" + method + "Result']");
            if (node == null) return new ApiResult { Success = false, Message = "Servis yanıtı anlaşılamadı (" + method + "Result bulunamadı)." };
            return new ApiResult
            {
                Success = ReadBool(node, "Success"),
                Message = ReadText(node, "Message"),
                NewId = ReadInt(node, "NewId"),
                UserId = ReadInt(node, "UserId"),
                UserName = ReadText(node, "UserName"),
                TempPassword = ReadText(node, "TempPassword")
            };
        }

        public async Task<ListResult> QueryAsync(string method, params string[] args)
        {
            var o = await SendAsync(method, args);
            if (o.Doc == null) return new ListResult { Success = false, Message = o.Error, SessionExpired = o.Expired };
            var node = o.Doc.SelectSingleNode("//*[local-name()='" + method + "Result']");
            var list = new ListResult { Success = true };
            if (node == null) return list;
            foreach (XmlNode item in node.ChildNodes)
            {
                if (item.NodeType != XmlNodeType.Element) continue;
                var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (XmlNode field in item.ChildNodes)
                    if (field.NodeType == XmlNodeType.Element) values[field.LocalName] = field.InnerText;
                list.Rows.Add(new Row(values));
            }
            return list;
        }

        private async Task<Outcome> SendAsync(string method, string[] args)
        {
            var o = new Outcome();
            if (string.IsNullOrWhiteSpace(ServiceUrl)) { o.Error = "App.config içindeki ServiceUrl ayarlanmamış."; return o; }
            var inner = new StringBuilder();
            if (args != null)
                for (int i = 0; i + 1 < args.Length; i += 2)
                    if (args[i + 1] != null) inner.Append("<" + args[i] + ">" + XmlEscape(args[i + 1]) + "</" + args[i] + ">");
            try
            {
                var xml = await PostSoapAsync(method, inner.ToString());
                var doc = new XmlDocument(); doc.LoadXml(xml);
                o.Doc = doc;
            }
            catch (WebException ex)
            {
                var detail = await DescribeAsync(ex);
                o.Error = ex.Response == null ? "Servise bağlanılamadı. " + ex.Message : detail;
                o.Expired = detail != null && detail.IndexOf("Oturum geçersiz", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception ex)
            {
                o.Error = "İstek tamamlanamadı: " + ex.Message;
            }
            return o;
        }

        private async Task<string> PostSoapAsync(string method, string innerXml)
        {
            var url = ServiceUrl.TrimEnd('/');
            var envelope = "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                "<soap:Envelope xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\">" +
                "<soap:Body><" + method + " xmlns=\"" + XmlEscape(ServiceNamespace) + "\">" + innerXml + "</" + method + "></soap:Body></soap:Envelope>";
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentType = "text/xml; charset=utf-8";
            // ASMX kuralı: SOAPAction = Namespace + "/" + MetotAdı (namespace sonundaki "/" tekrarlanmaz)
            request.Headers.Add("SOAPAction", "\"" + ServiceNamespace.TrimEnd('/') + "/" + method + "\"");
            if (!string.IsNullOrEmpty(SessionToken)) request.Headers.Add("X-Auth-Token", SessionToken);
            request.Timeout = 20000;
            var bytes = Encoding.UTF8.GetBytes(envelope);
            request.ContentLength = bytes.Length;
            using (var stream = await request.GetRequestStreamAsync()) await stream.WriteAsync(bytes, 0, bytes.Length);
            using (var response = (HttpWebResponse)await request.GetResponseAsync())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return await reader.ReadToEndAsync();
        }

        private static async Task<string> DescribeAsync(WebException ex)
        {
            string detail = ex.Message;
            if (ex.Response != null)
            {
                using (var reader = new StreamReader(ex.Response.GetResponseStream()))
                {
                    var body = await reader.ReadToEndAsync();
                    if (!string.IsNullOrWhiteSpace(body)) detail = ExtractFault(body) ?? detail;
                }
            }
            return detail;
        }

        private static LoginResult ParseLoginResponse(string xml)
        {
            var doc = new XmlDocument(); doc.LoadXml(xml);
            var resultNode = doc.SelectSingleNode("//*[local-name()='LoginResult']");
            if (resultNode == null)
                return new LoginResult { Success = false, Message = "Servis yanıtında LoginResult bulunamadı. WebService Login sözleşmesini kontrol edin." };
            bool success = ReadBool(resultNode, "Success");
            int branch;
            return new LoginResult
            {
                Success = success,
                UserId = ReadInt(resultNode, "UserId"),
                UserName = ReadText(resultNode, "UserName"),
                FullName = ReadText(resultNode, "FullName"),
                RoleName = ReadText(resultNode, "RoleName"),
                Token = ReadText(resultNode, "Token"),
                BranchId = int.TryParse(ReadText(resultNode, "BranchId"), out branch) ? (int?)branch : null,
                MustChangePassword = ReadBool(resultNode, "MustChangePassword"),
                Message = ReadText(resultNode, "Message") ?? (success ? "Giriş başarılı." : "Kullanıcı adı veya parola hatalı.")
            };
        }

        private static RegisterResult ParseRegisterResponse(string xml)
        {
            var doc = new XmlDocument(); doc.LoadXml(xml);
            var resultNode = doc.SelectSingleNode("//*[local-name()='RegisterResult']");
            if (resultNode == null)
                return new RegisterResult { Success = false, Message = "Servis yanıtında RegisterResult bulunamadı. WebService Register sözleşmesini kontrol edin." };
            bool success = ReadBool(resultNode, "Success");
            return new RegisterResult
            {
                Success = success,
                NewId = ReadInt(resultNode, "NewId"),
                Message = ReadText(resultNode, "Message") ?? (success ? "Hesap oluşturuldu." : "Hesap oluşturulamadı.")
            };
        }

        private static string Inv(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Iso(DateTime? value) { return value.HasValue ? value.Value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) : null; }
        private static string ReadText(XmlNode node, string name) { var n = node.SelectSingleNode("./*[local-name()='" + name + "']"); return n == null ? null : n.InnerText; }
        private static int ReadInt(XmlNode node, string name) { int value; return int.TryParse(ReadText(node, name), out value) ? value : 0; }
        private static bool ReadBool(XmlNode node, string name) { bool value; return bool.TryParse(ReadText(node, name), out value) && value; }
        private static string ExtractFault(string xml) { try { var d = new XmlDocument(); d.LoadXml(xml); var n = d.SelectSingleNode("//*[local-name()='faultstring']"); return n == null ? null : n.InnerText; } catch { return null; } }
        private static string XmlEscape(string value) { return System.Security.SecurityElement.Escape(value ?? "") ?? ""; }
    }
}
