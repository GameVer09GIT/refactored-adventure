namespace Blackwood.EditorTools
{
    /// <summary>
    /// Chữ kịch bản v11 (hai con quái; năm em là đốm sáng hiền). Nạp SAU TextCycle nên khóa trùng sẽ ghi đè bản v10.
    /// </summary>
    public static partial class BlackwoodContent
    {
        public static readonly (string, string, string)[] TextV11 =
        {
            ("mode.fivedays_hint", "Kịch bản mới: Bà Peake săn trong nhà, con quỷ săn ngoài trời. Năm hồn ma trẻ con cần bạn gọi đúng tên. Năm ngày, ngủ để lưu.",
                "New story: Mrs. Peake hunts indoors, the demon hunts outside. Five child ghosts need you to call them by their right names. Five days, sleep to save."),
            ("cycle.woke", "Những đốm sáng nhỏ, lạnh ngắt kéo bạn về chiếc giường của thợ cả.", "Small, ice-cold lights drag you back to the foreman's bed."),
            ("cycle.counter_weak", "Đốm sáng chỉ chập chờn rồi lẩn đi — em chưa nhận ra bạn. Tìm hai manh mối ★ để biết em là ai.",
                "The light only flickers and slips away — the child doesn't know you yet. Find two ★ clues to learn who they are."),
            ("cycle.give_relic", "[E] Gọi “{0}” và đặt {1} vào đốm sáng", "[E] Call “{0}” and place the {1} into the light"),
            ("cycle.seal_off", "Một dấu ấn trên cửa Sảnh Tế vừa tắt ({0}/{1}). Đốm sáng của em đang chờ trên bậc thềm Nhà Hale.",
                "A seal on the Ritual Hall door goes dark ({0}/{1}). The child's light waits on the steps of Hale House."),
            ("cycle.annie_start", "Một đốm sáng xanh lá chập chờn trong sương. Annie bắt đầu đếm — nó đang tới!", "A tiny green light flickers in the fog. Annie starts counting — it's coming!"),
            ("cycle.annie_stop", "Tiếng đếm tắt dần sau lưng. Bạn đã quay về kịp.", "The counting fades behind you. You made it back in time."),
            ("cycle.master_accept", "Bạn đưa tay ra. Năm đốm sáng lùi vào bóng tối và tắt dần.", "You reach out your hand. The five little lights back away into the dark and fade."),
            ("cycle.free.3", "Ra tới cổng, xe nổ máy, sương đã tan. Trên kính sau mờ hơi sương, năm dấu tay trẻ con lần lượt hiện lên; dấu tay nhỏ nhất vẫy vẫy. Năm đốm sáng bay lên từ bậc thềm Nhà Hale. Tiếng Henry: “Cảm ơn anh/chị.”",
                "At the gate the car starts and the fog has lifted. On the misted rear window, five small handprints appear one by one; the smallest one waves. Five little lights rise from the steps of Hale House. Henry's voice: “Thank you.”"),
            ("v11.free.julian", "Rồi một dấu tay người lớn hiện cạnh năm dấu tay nhỏ. Julian.", "Then an adult's handprint appears beside the five small ones. Julian."),
            ("v11.free.peake", "Ở cửa dinh thự, Bà Peake — mắt đã trong lại — cúi đầu rồi tan vào nắng.", "At the manor door, Mrs. Peake — her eyes clear again — bows her head and fades into the sunlight."),
            ("end.v10.lost.body", "Không còn ai kéo bạn về giường. Con quỷ đứng cuối giường. Năm đốm sáng run rẩy quanh bạn; ngoài cửa, chùm chìa khóa của Bà Peake lạch cạch.\nNhững gì bạn đã biết vẫn ở lại trong ngôi nhà.",
                "No one drags you back to bed anymore. The demon stands at its foot. Five little lights tremble around you; outside the door, Mrs. Peake's keys rattle.\nWhat you learned stays behind in the house."),
            ("end.v10.master.body", "Bạn thay con quỷ làm chủ nơi này; năm em và Bà Peake bị trói chặt hơn bao giờ hết.\nVài tháng sau, một chiếc xe dừng trước cổng. “Vào đi… nhà đang đợi.”",
                "You take the demon's place as master here; the five children and Mrs. Peake are bound tighter than ever.\nA few months later, a car stops at the gate. “Come in… the house is waiting.”"),

            // ---- lời kể khi dùng vật gọi hồn (đốm sáng hiện rõ, đứng yên)
            ("v10n.ollie.counter_fx", "Vệt đất làm đốm sáng xanh lam rõ hẳn. Có tiếng một cậu bé khóc gọi mẹ. Đốm sáng đứng yên — gọi tên em đi.",
                "The line of soil makes the blue light shine clear. A little boy sobs for his mother. The light holds still — call his name."),
            ("v10n.annie.counter_fx", "\"Giờ cơm rồi!\" Annie reo lên, đốm sáng xanh lá bay vụt về. Sương mỏng dần — con quỷ mất dấu bạn.",
                "\"Suppertime!\" Annie squeals and her green light darts home. The fog thins — the demon loses your trail."),
            ("v10n.rosie.counter_fx", "Lửa quanh đốm sáng cam tắt lịm. Có tiếng em cười khúc khích như đứng dưới mưa. Đốm sáng đứng yên chờ.",
                "The fire around the orange light dies out. A giggle, as if she's standing in the rain. The light waits, still."),
            ("v10n.toby.counter_fx", "Tiếng hộp nhạc vang lên. Tiếng khóc của Toby lặng dần; đốm sáng vàng đất nằm yên nghe tới hết bài.",
                "The music box plays. Toby's crying fades; the earthy little light lies still, listening until the song ends."),
            ("v10n.henry.counter_fx", "Trước ngọn nến, đốm sáng bạc thôi nhấp nháy. Em sáng đều và đứng yên.",
                "Before the candle, the silver light stops flickering. It glows steady and holds still."),

            // ---- đốm sáng báo khi quái tới gần (PHẦN 6)
            ("v11n.warn.peake", "Bà ấy tới! Trốn đi!", "She's coming! Hide!"),
            ("v11n.warn.demon", "Nó tới! Tắt đèn đi!", "It's coming! Turn off your light!"),
            ("v11n.warn.ollie.peake", "(tiếng gõ ly lanh canh) Ollie: Bà ấy tới đấy! Trốn đi!", "(a glass taps, clink-clink) Ollie: She's coming! Hide!"),
            ("v11n.warn.henry.peake", "Henry: Bà Peake sắp lên đây. Trốn đi!", "Henry: Mrs. Peake is coming up. Hide!"),
            ("v11n.warn.toby.peake", "Toby (thì thào): Tiếng chìa khóa… trốn đi… đừng bỏ tớ…", "Toby (whispering): Keys… hide… don't leave me…"),
            ("v11n.warn.rosie.demon", "Rosie: Đừng bật đèn ngoài này… nó thấy đấy!", "Rosie: Don't use a light out here… it can see it!"),
            ("v11n.demon_lost", "Tiếng cành gãy xa dần. Nó đã mất dấu bạn.", "The snapping branches fade away. It has lost you."),
            ("v11n.peake_called", "Năm đốm sáng cùng gọi: “Bà Peake, không ai bị bỏ lại.”", "Five little lights call out together: “Mrs. Peake, no one gets left behind.”"),
            ("v11n.peake_name", "Bà Peake", "Mrs. Peake"),
            ("v11n.peake_blocks", "Sau lưng bạn, Bà Peake đứng chắn cửa Sảnh Tế. Lần này bà không lùi bước.", "Behind you, Mrs. Peake bars the Ritual Hall door. This time she does not step aside."),
            // ---- lời Bà Peake (tiếng Anh; tiếng Việt lấy từ StoryData)
            ("v11.peake.0", "Giờ đi ngủ rồi. Ai còn thức?", "It's bedtime. Who's still awake?"),
            ("v11.peake.1", "Ollie… Annie… Rosie… Toby… Henry… đủ cả chưa?", "Ollie… Annie… Rosie… Toby… Henry… are we all here?"),
            ("v11.peake.2", "Đừng chạy trong nhà.", "No running in the house."),
            ("v11.peake.3", "Ông chủ không thích khách.", "The master doesn't care for guests."),
            ("v11.peake.4", "Tắt đi… tôi không muốn nhìn…", "Put it out… I don't want to see…"),
            ("v11.peake.5", "Mười hai giờ… lại mười hai giờ…", "Midnight… midnight again…"),
            ("v11.peake.6", "Tôi đã đứng đó. Tôi đã đứng đó.", "I stood there. I just stood there."),
            ("v11.peake.7", "Các con… các con vẫn gọi ta sao?", "Children… you still call my name?"),
            // ---- thành tựu v11
            ("ach.v11_called_name.title", "Gọi đúng tên", "By Their Right Name"), ("ach.v11_called_name.desc", "Đưa một em lên giai đoạn 2.", "Bring a child to stage 2."),
            ("ach.v11_free_ollie.title", "Ollie", "Ollie"), ("ach.v11_free_ollie.desc", "Giải trói Ollie.", "Unbind Ollie."),
            ("ach.v11_free_annie.title", "Annie", "Annie"), ("ach.v11_free_annie.desc", "Giải trói Annie.", "Unbind Annie."),
            ("ach.v11_free_rosie.title", "Rosie", "Rosie"), ("ach.v11_free_rosie.desc", "Giải trói Rosie.", "Unbind Rosie."),
            ("ach.v11_free_toby.title", "Toby", "Toby"), ("ach.v11_free_toby.desc", "Giải trói Toby.", "Unbind Toby."),
            ("ach.v11_free_henry.title", "Henry", "Henry"), ("ach.v11_free_henry.desc", "Giải trói Henry.", "Unbind Henry."),
            ("ach.v11_peake_free.title", "Bà ấy cũng được tha", "She Is Forgiven Too"), ("ach.v11_peake_free.desc", "Kết Siêu Thoát và đọc đủ nhật ký Bà Peake.", "Reach Set Free having read all of Mrs. Peake's diary."),
            ("ach.v11_four_nights.title", "Bốn đêm", "Four Nights"), ("ach.v11_four_nights.desc", "Phá lời nguyền trước hết đêm 4.", "Break the curse by the end of night 4."),
        };
    }
}
