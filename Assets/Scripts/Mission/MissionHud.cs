using UnityEngine;

namespace IronLine
{
    public enum RaidPhase
    {
        Assault,
        Uplink,
        Secured
    }

    public class MissionState : MonoBehaviour
    {
        public static MissionState Instance { get; private set; }

        public int Hostiles;
        public bool Complete;
        public float Elapsed;
        public float ClearTime;
        public float LastKillTime = -99f;
        public Health Player;
        public RaidPhase Phase = RaidPhase.Assault;
        public Vector3 Objective;
        public Vector3 RadioPoint;
        public bool HasObjective;
        public string Chatter = "";
        public float ChatterUntil;
        public float Uplink;
        public bool InRadio;

        public void Say(string line, float seconds)
        {
            Chatter = line;
            ChatterUntil = Time.time + seconds;
        }

        public void Mark(Vector3 worldPoint)
        {
            Objective = worldPoint;
            HasObjective = true;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!Complete && (Player == null || !Player.IsDead))
                Elapsed += Time.deltaTime;
        }

        public void RegisterKill()
        {
            Hostiles = Mathf.Max(0, Hostiles - 1);
            LastKillTime = Time.time;
            if (Hostiles == 0 && Phase == RaidPhase.Assault)
            {
                Phase = RaidPhase.Uplink;
                Mark(RadioPoint);
                Uplink = 0f;
                Say("Garrison down. Get to the radio and hold F.", 5f);
            }
        }

        public void FinishUplink()
        {
            if (Complete)
                return;

            Complete = true;
            Phase = RaidPhase.Secured;
            ClearTime = Elapsed;
            Uplink = 1f;
            Say("Uplink complete. The outpost is ours.", 5f);
        }
    }

    public class MissionHud : MonoBehaviour
    {
        public Health Player;
        public HitscanWeapon Weapon;
        public MissionState Mission;
        public FirstPersonController Motor;

        GUIStyle title;
        GUIStyle left;
        GUIStyle body;
        GUIStyle mag;
        GUIStyle smallRight;
        GUIStyle center;

        public void Bind(Health player, HitscanWeapon weapon, MissionState mission, FirstPersonController motor)
        {
            Player = player;
            Weapon = weapon;
            Mission = mission;
            Motor = motor;
        }

        void OnGUI()
        {
            if (title == null)
                BuildStyles();

            GUI.color = Color.white;
            GUI.matrix = Matrix4x4.identity;
            float width = Screen.width;
            float height = Screen.height;

            GUI.Label(new Rect(28, 18, 360, 22), "IRON LINE", title);
            GUI.Label(new Rect(28, 38, 420, 28), "RADIO OUTPOST", left);

            if (Mission != null)
            {
                string objective = Mission.Phase == RaidPhase.Uplink ? "Uplink the radio" : Mission.Complete ? "Outpost secure" : "Clear the garrison";
                GUI.Label(new Rect(28, 66, 460, 24), objective, left);
                GUI.Label(new Rect(width - 220, 24, 190, 28), Mission.Hostiles + "  HOSTILES", smallRight);
                if (Time.time - Mission.LastKillTime < 1.35f && Mission.Phase == RaidPhase.Assault)
                    GUI.Label(new Rect(width - 280, 56, 250, 24), "Hostile down", smallRight);
                if (Time.time < Mission.ChatterUntil && !string.IsNullOrEmpty(Mission.Chatter))
                {
                    GUI.color = new Color(0.75f, 0.9f, 1f);
                    GUI.Label(new Rect(28, height - 168, 640, 24), Mission.Chatter, left);
                    GUI.color = Color.white;
                }
            }

            DrawHealth(height);
            DrawAmmo(width, height);
            DrawUplink(width, height);
            DrawMarker(width, height);
            DrawCrosshair(width, height);
            DrawPain();
            DrawHitDirection(width, height);
            DrawBanner(width, height);
            DrawHelp(width, height);
            GUI.color = Color.white;
        }

        void DrawHealth(float height)
        {
            if (Player == null)
                return;

            float ratio = Player.Max <= 0f ? 0f : Player.Current / Player.Max;
            var bar = new Rect(28, height - 72, 230, 16);
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.Lerp(new Color(0.75f, 0.16f, 0.12f), new Color(0.45f, 0.78f, 0.32f), ratio);
            GUI.DrawTexture(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * Mathf.Clamp01(ratio), bar.height - 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(28, height - 96, 230, 22), Mathf.CeilToInt(Player.Current) + "  HP", left);
        }

        void DrawAmmo(float width, float height)
        {
            if (Weapon == null)
                return;

            GUI.Label(new Rect(width - 250, height - 132, 210, 54), Weapon.Mag.ToString(), mag);
            GUI.Label(new Rect(width - 250, height - 78, 210, 24), Weapon.Reserve + "   MK-16", smallRight);
            if (Weapon.Reloading)
            {
                GUI.color = new Color(1f, 0.78f, 0.35f);
                GUI.Label(new Rect(width - 250, height - 160, 210, 24), "RELOADING", smallRight);
                GUI.color = Color.white;
            }
            else if (Time.time - Weapon.PickupTime < 1.2f)
            {
                GUI.color = new Color(0.6f, 1f, 0.55f);
                GUI.Label(new Rect(width - 250, height - 160, 210, 24), "AMMO", smallRight);
                GUI.color = Color.white;
            }
        }

        void DrawCrosshair(float width, float height)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool dead = Player != null && Player.IsDead;
            bool clear = Mission != null && Mission.Complete;
            if (!locked || dead || clear)
                return;

            float gap = Motor != null && Motor.Aiming ? 3f : 8f;
            if (Motor != null)
                gap += Motor.Spread * 3.2f;
            float cx = width * 0.5f;
            float cy = height * 0.5f;
            const float length = 8f;
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(cx - gap - length, cy - 1f, length, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + gap, cy - 1f, length, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy - gap - length, 2f, length), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, length), Texture2D.whiteTexture);

            if (Weapon != null && Time.time < Weapon.MarkerUntil)
            {
                GUI.color = Weapon.Marker == 2 ? new Color(1f, 0.82f, 0.25f) : Color.white;
                Matrix4x4 matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));
                GUI.DrawTexture(new Rect(cx - 10f, cy - 1f, 6f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + 4f, cy - 1f, 6f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f, cy - 10f, 2f, 6f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f, cy + 4f, 2f, 6f), Texture2D.whiteTexture);
                GUI.matrix = matrix;
            }

            GUI.color = Color.white;
        }

        void DrawUplink(float width, float height)
        {
            if (Mission == null || Mission.Phase != RaidPhase.Uplink || Mission.Complete)
                return;

            string prompt = Mission.InRadio ? "HOLD F" : "REACH THE RADIO";
            GUI.Label(new Rect(0f, height * 0.62f, width, 28f), prompt, body);
            var bar = new Rect(width * 0.5f - 120f, height * 0.62f + 34f, 240f, 12f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = new Color(0.35f, 0.85f, 1f);
            GUI.DrawTexture(new Rect(bar.x + 2f, bar.y + 2f, (bar.width - 4f) * Mathf.Clamp01(Mission.Uplink), bar.height - 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawMarker(float width, float height)
        {
            if (Mission == null || !Mission.HasObjective || Mission.Complete || Motor == null || Motor.View == null)
                return;

            Vector3 screen = Motor.View.WorldToScreenPoint(Mission.Objective + Vector3.up * 1.4f);
            bool behind = screen.z < 0.2f;
            if (behind)
            {
                screen.x = width - screen.x;
                screen.y = height - screen.y;
            }

            float x = Mathf.Clamp(screen.x, 36f, width - 36f);
            float y = Mathf.Clamp(height - screen.y, 36f, height - 120f);
            GUI.color = behind ? new Color(1f, 0.45f, 0.3f, 0.7f) : new Color(1f, 0.72f, 0.28f);
            GUI.DrawTexture(new Rect(x - 6f, y - 6f, 12f, 12f), Texture2D.whiteTexture);
            float distance = Vector3.Distance(Motor.transform.position, Mission.Objective);
            GUI.Label(new Rect(x + 12f, y - 12f, 80f, 22f), Mathf.CeilToInt(distance) + "m", left);
            GUI.color = Color.white;
        }

        void DrawHitDirection(float width, float height)
        {
            if (Player == null || Motor == null || Motor.View == null || Player.IsDead)
                return;

            float pain = 1f - Mathf.Clamp01((Time.time - Player.LastDamageTime) / 0.7f);
            if (pain <= 0f)
                return;

            Vector3 incoming = Player.LastHitFrom - Motor.transform.position;
            if (incoming.sqrMagnitude < 0.01f)
                return;

            Vector3 local = Motor.View.transform.InverseTransformDirection(incoming);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            var pivot = new Vector2(width * 0.5f, height * 0.5f);
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pivot);
            GUI.color = new Color(1f, 0.15f, 0.08f, pain * 0.9f);
            GUI.DrawTexture(new Rect(pivot.x - 7f, pivot.y - 250f, 14f, 36f), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            GUI.color = Color.white;
        }

        void DrawPain()
        {
            if (Player == null)
                return;

            float pain = 1f - Mathf.Clamp01((Time.time - Player.LastDamageTime) / 0.4f);
            if (pain <= 0f || Player.IsDead)
                return;

            GUI.color = new Color(0.55f, 0f, 0f, pain * 0.38f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawBanner(float width, float height)
        {
            if (Player != null && Player.IsDead)
            {
                GUI.Label(new Rect(0f, height * 0.38f, width, 70f), "KILLED IN ACTION", center);
                GUI.Label(new Rect(0f, height * 0.38f + 64f, width, 30f), "R   retry", bodyCenter());
                return;
            }

            if (Mission != null && Mission.Complete)
            {
                GUI.Label(new Rect(0f, height * 0.36f, width, 70f), "OUTPOST SECURE", center);
                GUI.Label(new Rect(0f, height * 0.36f + 62f, width, 28f), Clock(Mission.ClearTime), bodyCenter());
                GUI.Label(new Rect(0f, height * 0.36f + 90f, width, 28f), "R   replay", bodyCenter());
            }
        }

        void DrawHelp(float width, float height)
        {
            float alpha = Mathf.Clamp01(1f - (Time.time - 9f) / 2f);
            if (alpha <= 0f)
                return;
            if ((Player != null && Player.IsDead) || (Mission != null && Mission.Complete))
                return;

            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(0f, height - 132f, width, 24f), "WASD move    Shift sprint    Ctrl slide    Space jump", bodyCenter());
            GUI.Label(new Rect(0f, height - 108f, width, 24f), "LMB fire    RMB aim    R reload    F uplink", bodyCenter());
            if (Cursor.lockState != CursorLockMode.Locked)
                GUI.Label(new Rect(0f, height * 0.46f, width, 30f), "Click to play", bodyCenter());
            GUI.color = Color.white;
        }

        GUIStyle bodyCenter()
        {
            return body;
        }

        static string Clock(float time)
        {
            int seconds = Mathf.Max(0, Mathf.FloorToInt(time));
            return $"{seconds / 60:0}:{seconds % 60:00}";
        }

        void BuildStyles()
        {
            title = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            title.normal.textColor = new Color(0.85f, 0.86f, 0.82f);

            left = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleLeft
            };
            left.normal.textColor = Color.white;

            body = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter
            };
            body.normal.textColor = Color.white;

            mag = new GUIStyle(GUI.skin.label)
            {
                fontSize = 42,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            mag.normal.textColor = Color.white;

            smallRight = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleRight
            };
            smallRight.normal.textColor = new Color(0.92f, 0.92f, 0.9f);

            center = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            center.normal.textColor = Color.white;
        }
    }
}
