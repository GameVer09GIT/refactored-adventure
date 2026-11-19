namespace Blackwood.EditorTools
{
    /// <summary>Chữ của chế độ Năm Ngày (kịch bản v10). Lời thoại/nhật ký gốc nằm trong StoryData; ở đây là chữ giao diện + bản tiếng Anh.</summary>
    public static partial class BlackwoodContent
    {
        public static readonly (string, string, string)[] TextCycle =
        {
            ("mode.choose", "Chọn chế độ", "Choose mode"),
            ("mode.classic", "Chiến dịch", "Campaign"),
            ("mode.fivedays", "Năm Ngày (bản thử)", "Five Days (preview)"),
            ("mode.fivedays_hint", "Kịch bản mới: năm hồn ma trẻ con, năm ngày, ngủ để lưu. Bản thử có Ollie.", "New story: five child ghosts, five days, sleep to save. Preview features Ollie."),
            ("prompt.sleep", "Ngủ (lưu)", "Sleep (save)"),
            ("cycle.phase.0", "Sáng", "Morning"),
            ("cycle.phase.1", "Hoàng hôn", "Dusk"),
            ("cycle.phase.2", "Chập tối", "Evening"),
            ("cycle.phase.3", "Nửa đêm", "Midnight"),
            ("cycle.phase.4", "Gần sáng", "Before dawn"),
            ("cycle.clock", "Ngày {0} · {1} · {2}", "Day {0} · {1} · {2}"),
            ("cycle.dusk_hint", "Trời sắp tối. Quay về Nhà Hale.", "Night is falling. Get back to Hale House."),
            ("cycle.slept", "Đã ngủ — đã lưu", "Slept — game saved"),
            ("cycle.woke", "Bàn tay nhỏ, lạnh ngắt kéo bạn về chiếc giường của thợ cả.", "Small, ice-cold hands drag you back to the foreman's bed."),
            ("cycle.lost", "Năm ngày. Giống hệt cậu ta.", "Five days. Just like him."),
            ("cycle.lost_sub", "Giấc mơ khép lại. Không còn ai kéo bạn về giường nữa.", "The dream closes. No one is left to drag you back to bed."),
            ("cycle.calendar", "Năm ngày nữa nó sẽ ăn anh/chị. Giống anh Julian. Cứu bọn em đi.", "In five days it will eat you. Like Julian. Please save us."),
            ("cycle.bed_note", "Trời tối thì đừng ra ngoài. Ngủ ở đây. Cái giường này an toàn. — J.", "Don't go outside after dark. Sleep here. This bed is safe. — J."),
            ("cycle.bed_carving", "Ngủ yên, chúng tôi gác.", "Sleep in peace, we keep watch."),
            ("cycle.stage_up", "{0}: {1}", "{0}: {1}"),
            ("cycle.counter_left", "{0} — còn {1} lần đêm nay", "{0} — {1} uses left tonight"),
        };
    }
}
