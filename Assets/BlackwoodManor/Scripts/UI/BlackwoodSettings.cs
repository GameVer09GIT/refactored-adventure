using System.Collections.Generic;
using System.Linq;
using Blackwood.Core;
using Blackwood.Horror;
using UnityEngine;

namespace Blackwood.UI
{
    /// <summary>Cài đặt người chơi (PlayerPrefs) + áp dụng vào game.</summary>
    public static class BlackwoodSettings
    {
        public static int ScreenMode = 1;        // 0 Toàn màn hình độc quyền, 1 Toàn màn hình không viền, 2 Cửa sổ
        public static int ResolutionIndex = -1;  // -1 = độ phân giải hiện tại
        public static bool VSync = true;
        public static int FpsCapIndex = 1;       // 30, 60, 120, 144, không giới hạn
        public static int Quality = -1;
        public static float Fov = 72f;
        public static float Brightness = 0f;
        public static bool FilmGrain = true, MotionBlur = true, ShowFps = false, Subtitles = true;
        public static float Master = 0.9f, Music = 0.8f, Sfx = 1f, Ambience = 0.85f, Voice = 1f;
        public static float Sensitivity = 15f;
        public static bool BrightnessCalibrated;
        public static bool VolumetricFog = true, CameraShakeOn = true;
        public static int SubtitleSize = 0; // 0 thường, 1 lớn, 2 rất lớn
        public static int DifficultyLevel = 1; // 0 dễ, 1 thường, 2 ác mộng
        public static bool DustMotesOn = true;
        /// <summary>Micro (v11): mặc định tắt — người chơi phải tự bật (coi như đồng ý).</summary>
        public static bool MicNoise, VoiceChat, AllowMimic;
        public static readonly float[] SubtitleScales = { 1f, 1.25f, 1.5f };

        public static readonly int[] FpsCaps = { 30, 60, 120, 144, -1 };

        /// <summary>Các mức chất lượng của game (bỏ mức "Mobile"/"PC" cũ của dự án mẫu).</summary>
        public static readonly string[] GameQualityLevels = { "Low", "Medium", "High", "Ultra" };

        public static int QualityIndexByName(string n)
        {
            var names = QualitySettings.names;
            int i = System.Array.IndexOf(names, n);
            if (i < 0) i = System.Array.IndexOf(names, "High");
            return i < 0 ? QualitySettings.GetQualityLevel() : i;
        }

        /// <summary>Vị trí của mức hiện tại trong GameQualityLevels (0..3).</summary>
        public static int GameQualitySlot
        {
            get
            {
                string n = Quality >= 0 && Quality < QualitySettings.names.Length ? QualitySettings.names[Quality] : "High";
                int i = System.Array.IndexOf(GameQualityLevels, n);
                return i < 0 ? 2 : i;
            }
            set => Quality = QualityIndexByName(GameQualityLevels[Mathf.Clamp(value, 0, GameQualityLevels.Length - 1)]);
        }
        static bool loaded;

        public static List<Resolution> Resolutions()
        {
            var list = Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.Last()).OrderBy(r => r.width * r.height).ToList();
            if (list.Count == 0) list.Add(Screen.currentResolution);
            return list;
        }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            ScreenMode = PlayerPrefs.GetInt("kh_screen", ScreenMode);
            ResolutionIndex = PlayerPrefs.GetInt("kh_res", ResolutionIndex);
            VSync = PlayerPrefs.GetInt("kh_vsync", VSync ? 1 : 0) == 1;
            FpsCapIndex = PlayerPrefs.GetInt("kh_fps", FpsCapIndex);
            Quality = QualityIndexByName(PlayerPrefs.GetString("kh_quality_name", "High"));
            Fov = PlayerPrefs.GetFloat("kh_fov", Fov);
            Brightness = PlayerPrefs.GetFloat("kh_bright", Brightness);
            FilmGrain = PlayerPrefs.GetInt("kh_grain", 1) == 1;
            MotionBlur = PlayerPrefs.GetInt("kh_blur", 1) == 1;
            ShowFps = PlayerPrefs.GetInt("kh_showfps", 0) == 1;
            Subtitles = PlayerPrefs.GetInt("kh_subs", 1) == 1;
            Master = PlayerPrefs.GetFloat("kh_vol_master", Master);
            Music = PlayerPrefs.GetFloat("kh_vol_music", Music);
            Sfx = PlayerPrefs.GetFloat("kh_vol_sfx", Sfx);
            Ambience = PlayerPrefs.GetFloat("kh_vol_amb", Ambience);
            Voice = PlayerPrefs.GetFloat("kh_vol_voice", Voice);
            Sensitivity = PlayerPrefs.GetFloat("kh_sens", Sensitivity);
            BrightnessCalibrated = PlayerPrefs.GetInt("kh_bright_set", 0) == 1;
            VolumetricFog = PlayerPrefs.GetInt("kh_vfog", 1) == 1;
            CameraShakeOn = PlayerPrefs.GetInt("kh_shake", 1) == 1;
            SubtitleSize = Mathf.Clamp(PlayerPrefs.GetInt("kh_subsize", 0), 0, 2);
            DifficultyLevel = Mathf.Clamp(PlayerPrefs.GetInt("kh_difficulty", 1), 0, 2);
            DustMotesOn = PlayerPrefs.GetInt("kh_dust", 1) == 1;
            MicNoise = PlayerPrefs.GetInt("kh_mic_noise", 0) == 1;
            VoiceChat = PlayerPrefs.GetInt("kh_voicechat", 0) == 1;
            AllowMimic = PlayerPrefs.GetInt("kh_mimic", 0) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("kh_screen", ScreenMode); PlayerPrefs.SetInt("kh_res", ResolutionIndex);
            PlayerPrefs.SetInt("kh_vsync", VSync ? 1 : 0); PlayerPrefs.SetInt("kh_fps", FpsCapIndex);
            if (Quality >= 0 && Quality < QualitySettings.names.Length) PlayerPrefs.SetString("kh_quality_name", QualitySettings.names[Quality]); PlayerPrefs.SetFloat("kh_fov", Fov); PlayerPrefs.SetFloat("kh_bright", Brightness);
            PlayerPrefs.SetInt("kh_grain", FilmGrain ? 1 : 0); PlayerPrefs.SetInt("kh_blur", MotionBlur ? 1 : 0);
            PlayerPrefs.SetInt("kh_showfps", ShowFps ? 1 : 0); PlayerPrefs.SetInt("kh_subs", Subtitles ? 1 : 0);
            PlayerPrefs.SetFloat("kh_vol_master", Master); PlayerPrefs.SetFloat("kh_vol_music", Music); PlayerPrefs.SetFloat("kh_vol_sfx", Sfx);
            PlayerPrefs.SetFloat("kh_vol_amb", Ambience); PlayerPrefs.SetFloat("kh_vol_voice", Voice);
            PlayerPrefs.SetFloat("kh_sens", Sensitivity); PlayerPrefs.SetInt("kh_bright_set", BrightnessCalibrated ? 1 : 0);
            PlayerPrefs.SetInt("kh_vfog", VolumetricFog ? 1 : 0); PlayerPrefs.SetInt("kh_shake", CameraShakeOn ? 1 : 0); PlayerPrefs.SetInt("kh_subsize", SubtitleSize);
            PlayerPrefs.SetInt("kh_difficulty", DifficultyLevel); PlayerPrefs.SetInt("kh_dust", DustMotesOn ? 1 : 0);
            PlayerPrefs.SetInt("kh_mic_noise", MicNoise ? 1 : 0); PlayerPrefs.SetInt("kh_voicechat", VoiceChat ? 1 : 0); PlayerPrefs.SetInt("kh_mimic", AllowMimic ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetDefaults()
        {
            ScreenMode = 1; ResolutionIndex = -1; VSync = true; FpsCapIndex = 1; Quality = QualityIndexByName("High");
            Fov = 72f; Brightness = 0f; FilmGrain = true; MotionBlur = true; ShowFps = false; Subtitles = true;
            Master = 0.9f; Music = 0.8f; Sfx = 1f; Ambience = 0.85f; Voice = 1f; Sensitivity = 15f;
            VolumetricFog = true; CameraShakeOn = true; SubtitleSize = 0; DifficultyLevel = 1; DustMotesOn = true;
            MicNoise = false; VoiceChat = false; AllowMimic = false;
        }

        /// <summary>Áp dụng cài đặt âm thanh/hiển thị nhẹ (gọi liên tục khi kéo slider).</summary>
        public static void ApplyLive()
        {
            AudioListener.volume = Master;
            AudioMix.Music = Music; AudioMix.Sfx = Sfx; AudioMix.Ambience = Ambience; AudioMix.Voice = Voice; AudioMix.Notify();
            var fx = HorrorPostFX.Instance;
            if (fx != null) { fx.Brightness = Brightness; fx.FilmGrainEnabled = FilmGrain; fx.MotionBlurEnabled = MotionBlur; }
            var pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc != null)
            {
                pc.mouseSensitivity = Sensitivity;
                var cam = pc.playerCamera != null ? pc.playerCamera.GetComponent<Camera>() : null;
                if (cam != null)
                {
                    cam.fieldOfView = Fov;
                    // Khóa cứng: camera người chơi luôn chạy hậu kỳ (Volume, nhìn đêm, DoF)
                    var acd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                    if (acd != null) acd.renderPostProcessing = true;
                }
            }
            BlackwoodHUD.SubtitlesEnabled = Subtitles;
            BlackwoodHUD.SubtitleScale = SubtitleScales[Mathf.Clamp(SubtitleSize, 0, 2)];
            Blackwood.Horror.CameraShake.Strength = CameraShakeOn ? 1f : 0f;
            Difficulty.Level = DifficultyLevel;
            DustMotes.Enabled = DustMotesOn;
            ApplyFog();
            HudExtras.ShowFps = ShowFps;
        }

        /// <summary>Sương thể tích: tắt hẳn hoặc theo mức chất lượng.</summary>
        public static void ApplyFog()
        {
            int slot = GameQualitySlot;
            Blackwood.Rendering.BWVolumetricFogFeature.QualityOverride = !VolumetricFog ? Blackwood.Rendering.BWVolumetricFogFeature.Quality.Off
                : slot == 0 ? Blackwood.Rendering.BWVolumetricFogFeature.Quality.Low
                : slot == 1 ? Blackwood.Rendering.BWVolumetricFogFeature.Quality.Medium : Blackwood.Rendering.BWVolumetricFogFeature.Quality.High;
        }

        /// <summary>Áp dụng toàn bộ (cả màn hình/chất lượng — có thể gây nháy).</summary>
        public static void ApplyAll()
        {
            ApplyLive();
            if (Quality >= 0 && Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != Quality) QualitySettings.SetQualityLevel(Quality, true);
            ApplyFog();
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : FpsCaps[Mathf.Clamp(FpsCapIndex, 0, FpsCaps.Length - 1)];
#if !UNITY_EDITOR
            var mode = ScreenMode == 0 ? FullScreenMode.ExclusiveFullScreen : ScreenMode == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            var res = Resolutions();
            var r = ResolutionIndex >= 0 && ResolutionIndex < res.Count ? res[ResolutionIndex] : Screen.currentResolution;
            Screen.SetResolution(r.width, r.height, mode);
#endif
        }
    }
}
