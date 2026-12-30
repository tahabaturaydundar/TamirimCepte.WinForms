using System;
using System.Collections.Generic;
using System.Globalization;

namespace TamirimCepte.Models
{
    public sealed class LoginResult
    {
        public bool Success { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; }
        public string Message { get; set; }
        public string Token { get; set; }
        public int? BranchId { get; set; }
        public bool MustChangePassword { get; set; }
    }

    public sealed class RegisterResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int NewId { get; set; }
    }

    /// <summary>Servis metodlarýnýn ortak sonucu (ServiceResult / CredentialResult).</summary>
    public sealed class ApiResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int NewId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string TempPassword { get; set; }
        public bool SessionExpired { get; set; }
    }

    /// <summary>Liste döndüren servis metodlarýnýn sonucu.</summary>
    public sealed class ListResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool SessionExpired { get; set; }
        public List<Row> Rows { get; set; }

        public ListResult() { Rows = new List<Row>(); }
    }

    /// <summary>SOAP yanýtýndaki tek bir kayýt (alan adý -> metin).</summary>
    public sealed class Row
    {
        private readonly Dictionary<string, string> values;

        public Row(Dictionary<string, string> values) { this.values = values; }

        public string S(string key) { string v; return values.TryGetValue(key, out v) ? v : null; }
        public int I(string key) { int n; return int.TryParse(S(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : 0; }
        public int? IN(string key) { int n; return int.TryParse(S(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? (int?)n : null; }
        public decimal M(string key) { decimal d; return decimal.TryParse(S(key), NumberStyles.Number, CultureInfo.InvariantCulture, out d) ? d : 0m; }
        public bool B(string key) { return string.Equals(S(key), "true", StringComparison.OrdinalIgnoreCase); }
        public DateTime? Dt(string key) { DateTime d; return DateTime.TryParse(S(key), CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? (DateTime?)d : null; }
    }
}
