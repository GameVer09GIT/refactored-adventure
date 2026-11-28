using System.Text;
using Blackwood.Core;

namespace Blackwood.Net
{
    public enum CoopRole { None = 0, Host = 1, Client = 2 }

    /// <summary>
    /// Trạng thái phiên co-op 2 người (kịch bản v11 §co-op): menu đặt <see cref="Pending"/> rồi nạp BW_Main;
    /// <see cref="CoopBootstrap"/> mở phòng/kết nối khi ván Năm Ngày đã chạy.
    /// </summary>
    public static class CoopSession
    {
        public const ushort DefaultPort = 7777;
        /// <summary>File lưu riêng của ván co-op (chỉ máy chủ phòng ghi) — không đụng 3 ô lưu chơi đơn.</summary>
        public const string SaveFile = "khoahon_save_coop.json";

        public static CoopRole Pending = CoopRole.None;
        public static string JoinAddress = "127.0.0.1";
        public static ushort Port = DefaultPort;

        /// <summary>Vai trò hiện tại sau khi mạng đã chạy.</summary>
        public static CoopRole Role { get; internal set; }
        public static bool Active => Role != CoopRole.None;
        public static bool IsHost => Role == CoopRole.Host;
        public static bool IsClient => Role == CoopRole.Client;

        public static void Clear()
        {
            Pending = CoopRole.None; Role = CoopRole.None;
            SaveSystem.OverrideFile = null; SaveSystem.Suppressed = false;
        }

        /// <summary>Menu: mở phòng. Máy chủ lưu vào file co-op riêng.</summary>
        public static void BeginHost(ushort port)
        {
            Pending = CoopRole.Host; Port = port;
            SaveSystem.OverrideFile = SaveFile; SaveSystem.Suppressed = false;
        }

        /// <summary>Menu: vào phòng bằng IP. Máy khách không ghi file lưu.</summary>
        public static void BeginJoin(string address, ushort port)
        {
            Pending = CoopRole.Client; JoinAddress = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim(); Port = port;
            SaveSystem.OverrideFile = SaveFile; SaveSystem.Suppressed = true;
        }
    }

    /// <summary>Luật vào phòng (logic thuần, có test): tối đa 2 người, mỗi người một nhân vật, cùng phiên bản giao thức.</summary>
    public static class CoopRules
    {
        public const int MaxPlayers = 2;
        public const string Protocol = "BW11";

        public enum Verdict { Ok, Full, SameCharacter, BadProtocol }

        public static byte[] Payload(int character) => Encoding.UTF8.GetBytes(Protocol + "|" + character);

        public static bool TryReadPayload(byte[] data, out int character)
        {
            character = -1;
            if (data == null || data.Length == 0) return false;
            var parts = Encoding.UTF8.GetString(data).Split('|');
            return parts.Length == 2 && parts[0] == Protocol && int.TryParse(parts[1], out character) && character >= 0 && character <= 1;
        }

        /// <param name="playersInRoom">số người đã ở trong phòng (tính cả máy chủ)</param>
        public static Verdict Approve(byte[] payload, int hostCharacter, int playersInRoom)
        {
            if (playersInRoom >= MaxPlayers) return Verdict.Full;
            if (!TryReadPayload(payload, out int c)) return Verdict.BadProtocol;
            if (c == hostCharacter) return Verdict.SameCharacter;
            return Verdict.Ok;
        }

        /// <summary>Khóa chữ báo lý do từ chối.</summary>
        public static string ReasonKey(Verdict v) =>
            v == Verdict.Full ? "coop.reject_full" : v == Verdict.SameCharacter ? "coop.reject_same" : v == Verdict.BadProtocol ? "coop.reject_version" : "";
    }
}
