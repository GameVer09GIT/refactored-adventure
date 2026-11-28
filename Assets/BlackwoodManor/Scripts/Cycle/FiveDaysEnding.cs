using System.Collections;
using System.Collections.Generic;
using Blackwood.Core;
using Blackwood.Horror;
using Blackwood.Narrative;
using Blackwood.Sequences;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Cắt cảnh kết thúc của chế độ Năm Ngày (kịch bản v11), gọi từ <see cref="EndingCutscenes"/> trước màn chữ kết:
    /// <list type="bullet">
    /// <item>Siêu Thoát: tỉnh dậy trong nắng sớm ở Nhà Hale → trong xe ở cổng, nhìn qua kính sau mờ hơi sương: năm dấu tay trẻ con
    /// lần lượt hiện (dấu nhỏ nhất vẫy), năm đốm sáng bay lên từ bậc thềm Nhà Hale; đủ băng thì thêm dấu tay người lớn của Julian;
    /// đủ nhật ký thì qua kính trước thấy Bà Peake ở cửa dinh thự cúi đầu rồi tan vào nắng → vỏ ốc.</item>
    /// <item>Hết Năm Ngày (Ác Mộng): con quỷ đứng cuối giường, năm đốm sáng run rẩy, tiếng chùm chìa khóa ngoài cửa.</item>
    /// <item>Tân Chủ Nhân: vài tháng sau, một chiếc xe dừng trước cổng; bóng người ở cửa sổ dinh thự.</item>
    /// </list>
    /// </summary>
    public class FiveDaysEnding : MonoBehaviour
    {
        public static FiveDaysEnding Instance { get; private set; }
        /// <summary>RitualV10 đặt trước khi gọi kết Siêu Thoát.</summary>
        public static bool JulianFreed, PeakeFreed;

        [SerializeField] private GameObject carModel, wispTemplate, demonModel;
        [SerializeField] private Transform porch;
        [SerializeField] private Vector3 carPos = new Vector3(86f, 10f, -18f);
        [SerializeField] private Vector3 mansionDoor = new Vector3(80.75f, 10f, 6.6f);
        [SerializeField] private Vector3 windowPos = new Vector3(92.7f, 18.02f, 8.3f);
        [SerializeField] private AudioClip engineLoop, lullaby, keysLoop, rumble;
        [SerializeField] private Color[] colors = { new Color(0.3f, 0.6f, 1f), new Color(0.4f, 0.9f, 0.4f), new Color(1f, 0.45f, 0.15f), new Color(0.75f, 0.55f, 0.3f), new Color(0.85f, 0.85f, 0.95f) };

        public void Configure(GameObject car, GameObject wisp, GameObject demon, Transform porchT, AudioClip engine, AudioClip lull, AudioClip keys, AudioClip rumbleClip)
        {
            carModel = car; wispTemplate = wisp; demonModel = demon; porch = porchT; engineLoop = engine; lullaby = lull; keysLoop = keys; rumble = rumbleClip;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        readonly List<Object> trash = new List<Object>();
        T Keep<T>(T o) where T : Object { trash.Add(o); return o; }

        public IEnumerator Play(EndingId id)
        {
            trash.Clear();
            HidePlayerBody();
            switch (id)
            {
                case EndingId.Liberation: yield return Free(); break;
                case EndingId.FiveDaysLost: yield return Lost(); break;
                case EndingId.MasterV10: yield return Master(); break;
            }
            CutsceneKit.SetFade(1f);
            foreach (var o in trash) if (o != null) Destroy(o);
            trash.Clear();
        }

        // ================================================================ Kết Siêu Thoát
        IEnumerator Free()
        {
            var d = FiveDaysDirector.Instance;
            CutsceneKit.SetFade(1f);
            Daylight(d);
            var music = Music(lullaby, 0.35f);

            // ---- 1. tỉnh dậy trên giường Nhà Hale, nắng sớm
            var bed = d != null ? d.BedSpawn : null;
            var bp = bed != null ? bed.position : porch.position + new Vector3(0f, 0.5f, -15f);
            var fwd = bed != null ? Flat(bed.forward) : Vector3.forward;
            var cam = CutsceneKit.Begin(bp + Vector3.up * 0.55f, Quaternion.LookRotation(fwd * 0.8f + Vector3.up * 0.55f), 60f);
            // nắng sớm hắt vào phòng
            var morning = Keep(new GameObject("BW_EndMorning")).AddComponent<Light>();
            morning.type = LightType.Point; morning.range = 8f; morning.intensity = 4f; morning.color = new Color(1f, 0.78f, 0.52f); morning.shadows = LightShadows.None;
            morning.transform.position = bp + fwd * 1.6f + Vector3.up * 1.9f;
            yield return CutsceneKit.Fade(0f, 2.2f);
            StartCoroutine(Drift(cam.transform, Quaternion.LookRotation(fwd + Vector3.up * 0.05f), 5f));
            yield return CutsceneKit.Line(T.Get("cycle.free.1"), 4.2f);
            yield return CutsceneKit.Line(T.Get("cycle.free.2"), 3.6f);
            yield return CutsceneKit.Fade(1f, 1.2f);

            // ---- 2. xe ở cổng: quay từ phía sau xe, nhìn vào kính sau mờ hơi sương
            var porchP = porch != null ? porch.position : new Vector3(89f, 10f, -47.3f);
            var carF = Flat(carPos - porchP);
            var car = SpawnCar(Quaternion.LookRotation(carF));
            var eng = car.AddComponent<AudioSource>(); eng.clip = engineLoop; eng.loop = true; eng.spatialBlend = 0f; eng.volume = 0.32f * AudioMix.Sfx;
            if (engineLoop != null) eng.Play();
            ClearCarGlass(car);
            var glass = MistGlass.Create(car.transform);
            Keep(glass.gameObject);
            var glassC = car.transform.TransformPoint(new Vector3(0f, 1.12f, -1.22f));
            var behind = car.transform.TransformPoint(new Vector3(0.35f, 1.55f, -4.4f));
            cam.transform.SetPositionAndRotation(behind, Quaternion.LookRotation(glassC - behind));
            cam.fieldOfView = 30f;
            yield return CutsceneKit.Fade(0f, 1.6f);
            StartCoroutine(Shake(car.transform, 14f)); // máy nổ, thân xe rung nhẹ
            StartCoroutine(CutsceneKit.Line(T.Get("v11.end.gate"), 3.4f));
            yield return CutsceneKit.Wait(2.4f);
            // năm dấu tay trẻ con lần lượt hiện lên; dấu nhỏ nhất (Henry) vẫy vẫy
            StartCoroutine(CutsceneKit.Line(T.Get("v11.end.prints"), 6f));
            var spots = new[] { new Vector2(0.2f, 0.4f), new Vector2(0.35f, 0.6f), new Vector2(0.5f, 0.38f), new Vector2(0.65f, 0.6f), new Vector2(0.8f, 0.42f) };
            float[] sizes = { 1.05f, 1f, 0.95f, 0.9f, 0.72f };
            float[] tilt = { 14f, -6f, 4f, -12f, 8f };
            for (int i = 0; i < 5; i++)
            {
                StartCoroutine(glass.Print(spots[i], sizes[i], tilt[i], 0.7f));
                yield return CutsceneKit.Wait(0.8f);
            }
            yield return CutsceneKit.Wait(0.4f);
            yield return glass.Wave(spots[4], sizes[4], tilt[4]);
            yield return CutsceneKit.Wait(1.2f);

            // ---- cảnh rộng ở bậc thềm Nhà Hale: năm đốm sáng bay lên
            yield return CutsceneKit.Fade(1f, 0.7f);
            var toRoad = Flat(carPos - porchP);
            var side = Vector3.Cross(Vector3.up, toRoad);
            var wide = porchP + toRoad * 9.5f + side * 2.2f + Vector3.up * 1.1f;
            cam.transform.SetPositionAndRotation(wide, Quaternion.LookRotation(porchP + Vector3.up * 2.6f - wide));
            cam.fieldOfView = 52f;
            for (int i = 0; i < 5; i++) StartCoroutine(Rise(i, porchP + side * ((i - 2) * 0.9f) + Vector3.up * 0.7f, 0.9f + 0.4f * i));
            yield return CutsceneKit.Fade(0f, 0.9f);
            StartCoroutine(Drift(cam.transform, Quaternion.LookRotation(porchP + Vector3.up * 4f - wide), 7f));
            yield return CutsceneKit.Line(T.Get("v11.end.lights"), 4.2f);
            yield return CutsceneKit.Line(T.Get("v11.end.thanks"), 3.4f, new Color(0.85f, 0.88f, 0.95f));
            if (JulianFreed)
            {
                // quay lại kính sau: thêm một dấu tay người lớn
                yield return CutsceneKit.Fade(1f, 0.6f);
                cam.transform.SetPositionAndRotation(behind, Quaternion.LookRotation(glassC - behind));
                cam.fieldOfView = 30f;
                yield return CutsceneKit.Fade(0f, 0.8f);
                StartCoroutine(glass.Print(new Vector2(0.5f, 0.74f), 1.45f, -4f, 1.2f));
                yield return CutsceneKit.Line(T.Get("v11.free.julian"), 4.5f, new Color(0.85f, 0.9f, 0.95f));
            }

            // ---- 3. qua kính trước: Bà Peake ở cửa dinh thự cúi đầu rồi tan vào nắng
            if (PeakeFreed && AI.HousekeeperAI.Instance != null)
            {
                yield return CutsceneKit.Fade(1f, 0.9f);
                var door = Ground(mansionDoor);
                var eye = car.transform.TransformPoint(new Vector3(-0.3f, 1.2f, 0.25f));
                var peake = StagePeake(door, eye);
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(door + Vector3.up * 1.1f - eye));
                cam.fieldOfView = 17f;
                yield return CutsceneKit.Fade(0f, 1.4f);
                StartCoroutine(CutsceneKit.Line(T.Get("v11.free.peake"), 6f, new Color(0.85f, 0.88f, 0.95f)));
                var bow = peake.GetComponent<BowPose>() ?? peake.AddComponent<BowPose>();
                for (float t = 0f; t < 1.4f; t += Time.deltaTime) { bow.Angle = Mathf.SmoothStep(0f, 32f, t / 1.4f); yield return null; }
                yield return CutsceneKit.Wait(0.8f);
                yield return FadeAway(peake, door, 2.6f);
                yield return CutsceneKit.Wait(1.2f);
            }

            // ---- 4. vỏ ốc
            yield return CutsceneKit.Fade(1f, 1.6f);
            if (eng != null) eng.Stop();
            yield return CutsceneKit.Line(T.Get("cycle.free.4"), 4.2f, new Color(0.9f, 0.88f, 0.8f));
            yield return FadeMusic(music, 1.5f);
        }

        /// <summary>Một đốm sáng bay lên, lắc nhẹ, rồi mờ dần.</summary>
        IEnumerator Rise(int k, Vector3 from, float delay)
        {
            yield return CutsceneKit.Wait(delay);
            var w = SpawnWisp(k, from, 1.8f);
            var wl = w.GetComponentInChildren<Light>(); if (wl != null) { wl.range = 7f; wl.intensity = 6f; }
            var l = w.GetComponentInChildren<Light>();
            float i0 = l != null ? l.intensity : 0f;
            for (float t = 0f; t < 7f; t += Time.deltaTime)
            {
                w.transform.position = from + new Vector3(Mathf.Sin(t * 1.3f + k) * 0.45f, t * 0.45f + t * t * 0.03f, Mathf.Cos(t * 1.1f + k) * 0.25f);
                if (l != null) l.intensity = i0 * Mathf.Clamp01(1.6f - t / 4.5f);
                if (t > 5f) w.transform.localScale = Vector3.one * 1.8f * Mathf.Clamp01((7f - t) / 2f);
                yield return null;
            }
            w.SetActive(false);
        }

        GameObject SpawnWisp(int k, Vector3 at, float scale)
        {
            var c = colors[k % colors.Length];
            GameObject w;
            if (wispTemplate != null) { w = Keep(Instantiate(wispTemplate, at, Quaternion.identity)); w.SetActive(true); }
            else w = Keep(new GameObject("EndWisp"));
            w.transform.position = at; w.transform.localScale = Vector3.one * scale;
            var l = w.GetComponentInChildren<Light>();
            if (l == null) { l = w.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; }
            l.range = 6f; l.intensity = 4f; l.color = c;
            foreach (var ps in w.GetComponentsInChildren<ParticleSystem>()) { var m = ps.main; m.startColor = c; ps.Play(); }
            foreach (var r in w.GetComponentsInChildren<Renderer>()) if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
            return w;
        }

        GameObject SpawnCar(Quaternion rot)
        {
            GameObject car = carModel != null ? Instantiate(carModel) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            Keep(car);
            foreach (var c in car.GetComponentsInChildren<Collider>()) Destroy(c);
            car.transform.SetPositionAndRotation(Ground(carPos), rot);
            return car;
        }

        /// <summary>Đưa Bà Peake thật ra cửa dinh thự: tắt AI/điều hướng/tiếng bước, đứng yên nhìn về xe.</summary>
        GameObject StagePeake(Vector3 door, Vector3 lookAt)
        {
            var hk = AI.HousekeeperAI.Instance;
            var go = hk.gameObject;
            foreach (var mb in go.GetComponents<MonoBehaviour>()) if (!(mb is BowPose)) mb.enabled = false;
            var ag = go.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false;
            go.SetActive(true);
            go.transform.SetPositionAndRotation(door, Quaternion.LookRotation(Flat(lookAt - door)));
            var an = go.GetComponentInChildren<Animator>();
            if (an != null) { an.SetFloat("Speed", 0f); an.speed = 1f; }
            foreach (var a in go.GetComponentsInChildren<AudioSource>()) a.Stop();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            return go;
        }

        /// <summary>
        /// Tan vào nắng: hạt sáng ấm bốc lên, ánh nắng dâng lên trùm lấy bà, chớp sáng rồi bà không còn ở đó; hạt sáng bay nốt.
        /// (Không đổi vật liệu sang trong suốt lúc chạy: biến thể shader đó có thể chưa biên dịch hoặc bị lược khi build.)
        /// </summary>
        IEnumerator FadeAway(GameObject who, Vector3 feet, float seconds)
        {
            var motes = Keep(Motes(feet + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.55f)));
            var glow = Keep(new GameObject("BW_PeakeGlow")).AddComponent<Light>();
            glow.transform.position = feet + new Vector3(0f, 1.3f, 0f) + who.transform.forward * 0.7f;
            glow.type = LightType.Point; glow.range = 6f; glow.color = new Color(1f, 0.86f, 0.62f); glow.shadows = LightShadows.None;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { glow.intensity = Mathf.Pow(t / seconds, 2f) * 28f; yield return null; }
            yield return CutsceneKit.Fade(0.75f, 0.25f, new Color(1f, 0.95f, 0.85f));
            foreach (var r in who.GetComponentsInChildren<Renderer>()) r.enabled = false;
            yield return CutsceneKit.Fade(0f, 1.3f, new Color(1f, 0.95f, 0.85f));
            var em = motes.GetComponent<ParticleSystem>().emission; em.rateOverTime = 25f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { glow.intensity = Mathf.Lerp(28f, 0f, t / 1.5f); yield return null; }
            em.enabled = false;
        }

        /// <summary>Kính gốc của xe màu tối che cảnh bên ngoài: thay bằng vật liệu gần như trong suốt (tấm hơi nước đóng vai mặt kính).</summary>
        void ClearCarGlass(GameObject car)
        {
            var clear = Keep(new Material(Shader.Find("Sprites/Default")) { color = new Color(0.8f, 0.85f, 0.9f, 0.05f) });
            foreach (var r in car.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.Contains("Glass")) ms[i] = clear;
                r.sharedMaterials = ms;
            }
        }

        static GameObject Motes(Vector3 at, Color c)
        {
            var go = new GameObject("BW_EndMotes");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2.6f; main.startSpeed = 0.25f; main.startSize = 0.05f; main.startColor = c;
            main.gravityModifier = -0.08f; main.maxParticles = 400; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 90f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.55f, 1.7f, 0.4f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            r.sharedMaterial.SetTexture("_BaseMap", Dot());
            r.sharedMaterial.SetFloat("_Surface", 1f); r.sharedMaterial.SetFloat("_Blend", 2f); // cộng sáng
            r.sharedMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); r.sharedMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            r.sharedMaterial.SetFloat("_ZWrite", 0f); r.sharedMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); r.sharedMaterial.renderQueue = 3000;
            ps.Play();
            return go;
        }

        // ================================================================ Hết Năm Ngày (Ác Mộng)
        IEnumerator Lost()
        {
            var d = FiveDaysDirector.Instance;
            var bed = d != null ? d.BedSpawn : null;
            if (bed == null) yield break;
            CutsceneKit.SetFade(1f);
            var fwd = Flat(bed.forward);
            var foot = Ground(bed.position + fwd * 4.2f);
            var eye0 = bed.position + Vector3.up * 0.75f;
            var cam = CutsceneKit.Begin(eye0, Quaternion.LookRotation(foot + Vector3.up * 1.7f - eye0), 50f);
            // đêm cuối cùng: tối hẳn, chỉ còn ánh đỏ của con quỷ và ánh các đốm sáng
            RenderSettings.ambientLight = RenderSettings.ambientLight * 0.35f;
            var red = Keep(new GameObject("BW_LostRed")).AddComponent<Light>();
            red.type = LightType.Point; red.range = 6f; red.intensity = 3f; red.color = new Color(0.9f, 0.12f, 0.06f); red.shadows = LightShadows.None;
            red.transform.position = foot + Vector3.up * 2.2f - fwd * 0.8f;
            if (demonModel != null)
            {
                var dm = Keep(Instantiate(demonModel, foot, Quaternion.LookRotation(-fwd)));
                dm.SetActive(true);
                foreach (var c in dm.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            var right = Vector3.Cross(Vector3.up, fwd);
            var kids = new List<(Transform t, Vector3 p)>();
            for (int k = 0; k < 5; k++)
            {
                float sideK = (k - 2) * 0.62f + (k < 2 ? -0.35f : k > 2 ? 0.35f : 0f);
                var p = bed.position + fwd * (1.5f + 0.35f * (k % 2)) + right * sideK + Vector3.up * (0.85f + 0.12f * (k % 3));
                if (k == 2) p += Vector3.down * 0.45f; // em giữa nép thấp, không che con quỷ
                kids.Add((SpawnWisp(k, p, 0.8f).transform, p));
            }
            AudioSource keys = null;
            if (keysLoop != null) { keys = Keep(new GameObject("BW_Keys")).AddComponent<AudioSource>(); keys.clip = keysLoop; keys.loop = true; keys.volume = 0.35f * AudioMix.Sfx; keys.Play(); }
            yield return CutsceneKit.Fade(0f, 2f);
            var p0 = cam.transform.position;
            for (float t = 0f; t < 6.5f; t += Time.deltaTime)
            {
                foreach (var kv in kids) kv.t.position = kv.p + Random.insideUnitSphere * 0.03f + Vector3.up * Mathf.Sin(t * 9f + kv.p.x) * 0.02f; // run rẩy
                cam.transform.position = p0 + fwd * t * 0.08f;
                yield return null;
            }
            if (rumble != null) AmbientScares.Play2D(rumble, 0.8f);
            HorrorPostFX.Instance?.Flash(0.7f);
            yield return CutsceneKit.Fade(1f, 0.8f);
            if (keys != null) keys.Stop();
        }

        // ================================================================ Tân Chủ Nhân
        IEnumerator Master()
        {
            CutsceneKit.SetFade(1f);
            yield return CutsceneKit.Line(T.Get("end.2.later"), 2.5f);
            // nhìn từ phía cổng lên cửa sổ tầng 2; có vật cản (nhà kho, hàng rào) thì đặt camera ngay trước vật cản
            var target = windowPos + Vector3.up * 0.9f;
            var view = target + new Vector3(0.3f, -4.4f, -23f);
            var dir = (view - target).normalized;
            if (Physics.Linecast(target + dir * 1.5f, view, out var block, ~0, QueryTriggerInteraction.Ignore)) view = block.point - dir * 0.6f;
            var cam = CutsceneKit.Active ? CutsceneKit.Camera : CutsceneKit.Begin(view, Quaternion.identity, 38f);
            cam.transform.SetParent(null);
            cam.transform.SetPositionAndRotation(view, Quaternion.LookRotation(windowPos + Vector3.up * 0.9f - view));
            cam.fieldOfView = 38f;
            Keep(CutsceneKit.Silhouette(windowPos, view));
            var glow = Keep(new GameObject("BW_WindowGlow")).AddComponent<Light>();
            glow.transform.position = windowPos + new Vector3(0f, 1.4f, 1.6f); glow.type = LightType.Point; glow.range = 7f; glow.intensity = 45f; glow.color = new Color(1f, 0.4f, 0.2f);
            var car = SpawnCar(Quaternion.Euler(0f, 20f, 0f));
            var hl = car.AddComponent<Light>(); hl.type = LightType.Spot; hl.range = 30f; hl.spotAngle = 55f; hl.intensity = 20f; hl.color = new Color(1f, 0.92f, 0.78f);
            yield return CutsceneKit.Fade(0f, 2f);
            yield return CutsceneKit.Wait(1.5f);
            for (float t = 0f; t < 3f; t += Time.deltaTime) { cam.fieldOfView = Mathf.Lerp(38f, 18f, t / 3f); yield return null; }
            yield return CutsceneKit.Line(T.Get("end.2.quote"), 3.5f, new Color(0.9f, 0.3f, 0.25f));
        }

        // ================================================================ tiện ích
        /// <summary>Thân người chơi (góc nhìn thứ nhất, không đầu) không được lọt vào khung hình cắt cảnh.</summary>
        static void HidePlayerBody()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc == null) return;
            foreach (var r in pc.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        static Texture2D dot;
        /// <summary>Chấm sáng tròn mềm cho hạt bụi nắng.</summary>
        static Texture2D Dot()
        {
            if (dot != null) return dot;
            dot = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f)) / 16f;
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            dot.Apply(false);
            return dot;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

        static Vector3 Ground(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore) ? h.point : p;
        }

        static IEnumerator Shake(Transform t, float seconds)
        {
            var p0 = t.position;
            for (float k = 0f; k < seconds && t != null; k += Time.deltaTime) { t.position = p0 + new Vector3(0f, Mathf.Sin(k * 47f) * 0.004f + Mathf.Sin(k * 31f) * 0.003f, 0f); yield return null; }
            if (t != null) t.position = p0;
        }

        static IEnumerator Drift(Transform t, Quaternion to, float seconds)
        {
            var from = t.rotation;
            for (float k = 0f; k < seconds && t != null; k += Time.deltaTime) { t.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, k / seconds)); yield return null; }
        }

        AudioSource Music(AudioClip c, float vol)
        {
            if (c == null) return null;
            var a = Keep(new GameObject("BW_EndMusic")).AddComponent<AudioSource>();
            a.clip = c; a.loop = true; a.spatialBlend = 0f; a.volume = vol * AudioMix.Music; a.Play();
            return a;
        }

        static IEnumerator FadeMusic(AudioSource a, float seconds)
        {
            if (a == null) yield break;
            float v = a.volume;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { a.volume = Mathf.Lerp(v, 0f, t / seconds); yield return null; }
            a.Stop();
        }

        /// <summary>Ánh sáng ban ngày + bớt sương cho cảnh sáng sớm (sương đã tan).</summary>
        void Daylight(FiveDaysDirector d)
        {
            // giữ sương ban ngày của game (bớt sương quá thì lộ bầu trời đêm đen), chỉ ngả màu sương sang ấm
            if (d != null) d.ForceDaylight();
            var go = Keep(new GameObject("BW_EndMorningVolume"));
            var v = go.AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 90;
            var p = Keep(ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>());
            var f = p.Add<Rendering.BWVolumetricFog>(true);
            f.density.value = 0.01f; f.mainLightIntensity.value = 0.35f; f.additionalLightsIntensity.value = 0.6f; f.baseHeight.value = 10f; f.heightFalloff.value = 0.4f;
            f.tint.value = new Color(1f, 0.88f, 0.78f);
            v.sharedProfile = p;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.78f, 0.7f, 0.62f), 0.35f);
            var sun = Keep(new GameObject("BW_EndSun")).AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.8f, 0.6f); sun.intensity = 0.9f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(12f, 70f, 0f);
            StormDirector.RainBoost = 0f;
        }
    }
}
