using System;
using System.Collections.Generic;
using UnityEngine;

namespace NavalStrike
{
    public class NavalDirector : MonoBehaviour
    {
        public static NavalDirector Instance { get; private set; }
        public NavalShip Player;
        public Camera gameCamera;
        public NavalShip[] enemies;
        public AudioClip cannonClip, missileClip, impactClip, explosionClip, oceanAmbience, engineAmbience, lockClip, winClip, sirenClip, deckFootstepClip;
        public Material thermalMaterial;
        [Header("Mission")]
        public int targetKills = 5;
        public int kills;
        public int firedMissiles;
        public int hitCount;
        public int selectedWeapon = 1; // 0 = cannon, 1 = missile
        public bool Playing = true;
        public bool gameWon;
        public bool gameLost;
        public float gameTime;
        public int missileAmmo = 26;
        public float nextShotTime, nextMissileTime;
        public float lockProgress;
        [Header("Tactical balance - missile combat only")]
        public float openingSafeSeconds = 40f;
        public float fleetSalvoIntervalMin = 32f;
        public float fleetSalvoIntervalMax = 46f;
        public float maxEngagementRange = 40000f;
        public float playerSalvoSeconds = 1.35f;
        private float nextFleetLaunch;
        private NavalShip aimedShip;
        private NavalShip previousAimedShip;
        private float rangedDistance = 40000f;
        private int zoomIndex = 0; // 3x / 6x / 12x, visible target stays intentionally small
        private static readonly float[] opticsFov = {20f, 10f, 5f};
        private static readonly string[] opticsLabels = {"3X", "6X", "12X"};
        private Texture2D scopeVignette;
        private bool playedLockBeep;
        private float nextLockBeep;
        private const float ScopeRadius = 350f;

        private Vector3 pointOfAim;
        private float estimatedHitChance;
        private bool sightHasReturn;
        private NavalShip selectedTarget;
        private AudioSource seaSound;
        private float camYaw, camPitch = 0f;
        private bool thermal;
        private int cameraMode; // 0 chase (attached orbit), 1 bridge gunner, 2 walking on ship deck
        private Vector3 deckWalkLocal = new Vector3(0f,9f,10f);
        private float nextFootstep;
        public bool DeckWalking => cameraMode==2;
        private bool paused;
        private Texture2D darkPanel;
        private Texture2D radarBackground;
        private GUIStyle titleStyle, hudStyle, smallStyle, tinyStyle, orangeStyle, bigStyle;
        private bool stylesBuilt;
        private bool flashHit;
        private float flashTime;
        public NavalShip SelectedTarget => selectedTarget;
        public bool ThermalEnabled => thermal;
        private static readonly Color cyan = new Color(.40f,.91f,1f);
        private void Awake()
        {
            Instance=this;
            Playing=true;
            gameWon=false; gameLost=false;
            selectedWeapon=1; // missiles exclusively
            missileAmmo = Mathf.Max(120, missileAmmo); // enough for long-range guided engagements
            // Serialized V3 scenes retain V3 Inspector values; force the V5 balance at runtime.
            openingSafeSeconds = 40f;
            fleetSalvoIntervalMin = 32f;
            fleetSalvoIntervalMax = 46f;
            maxEngagementRange = 40000f;
            nextFleetLaunch = Time.time + openingSafeSeconds;
            // The original map was tuned to 2km: at 30km targets would be clipped/fogged away.
            if (gameCamera != null) gameCamera.farClipPlane = 70000f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 24000f;
            RenderSettings.fogEndDistance = 65000f;
            darkPanel = Solid(new Color(.012f,.05f,.08f,.79f));
            radarBackground = Solid(new Color(.015f,.12f,.17f,.75f));
            seaSound = gameObject.AddComponent<AudioSource>();
            seaSound.clip=oceanAmbience; seaSound.loop=true; seaSound.volume=.25f; seaSound.spatialBlend=0f;
            if (oceanAmbience!=null) seaSound.Play();
            if (gameCamera!=null)
            {
                var effect=gameCamera.gameObject.GetComponent<NavalThermal>() ?? gameCamera.gameObject.AddComponent<NavalThermal>();
                effect.material = thermalMaterial;
                effect.active=false;
            }
        }
        private void Start()
        {
            var allShips = UnityEngine.Object.FindObjectsByType<NavalShip>();
            if (Player == null)
            {
                foreach (var vessel in allShips)
                    if (vessel != null && vessel.playerShip) { Player = vessel; break; }
            }
            if (enemies == null || enemies.Length == 0)
                enemies = Array.FindAll(allShips, vessel => vessel != null && !vessel.playerShip);
            if (Player == null)
            {
                Debug.LogError("NAVAL STRIKE: Player NavalShip component is missing. Stop Play and choose NAVAL STRIKE > 00 - REPAIR MISSING SCRIPTS + REBUILD.");
                return;
            }
            CreateFarOceanVisual();
            DeployLongRangeFleet();
            SelectNextTarget();
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
        private void Update()
        {
            if (NavalInput.Pause)
            {
                paused = !paused;
                Playing = !paused && !gameWon && !gameLost;
                Time.timeScale = paused ? 0f : 1f;
                Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible=paused;
            }
            if (gameWon || gameLost)
            {
                if (NavalInput.Restart) RestartScene();
                return;
            }
            if (!Playing || Player==null || gameCamera==null) return;
            gameTime+=Time.deltaTime;
            if (NavalInput.Thermal) { thermal=!thermal; var fx=gameCamera.GetComponent<NavalThermal>(); if(fx!=null) fx.active=thermal; }
            if (NavalInput.Camera) cameraMode=(cameraMode+1)%3;
            // Gun and weapon swap inputs intentionally disabled: guided missiles only.
            selectedWeapon=1;
            if (NavalInput.NextTarget) SelectNextTarget();
            if (selectedTarget == null || !selectedTarget.alive) SelectNextTarget();
            bool scoped = thermal || NavalInput.ScopeHeld;
            if (scoped) zoomIndex = Mathf.Clamp(zoomIndex + NavalInput.ZoomStep, 0, opticsFov.Length - 1);
            Vector2 look = NavalInput.Look;
            float precision = scoped ? Mathf.Lerp(.42f, .12f, zoomIndex / 2f) : .70f;
            camYaw += look.x * precision;
            camPitch = Mathf.Clamp(camPitch - look.y * (scoped ? precision * .8f : .55f), -23f, 46f);
            if (aimedShip != previousAimedShip)
            {
                previousAimedShip=aimedShip;
                lockProgress=0f;
            }
            bool sightLocked = aimedShip != null && aimedShip.alive && (thermal || NavalInput.ScopeHeld || cameraMode == 1);
            lockProgress = Mathf.MoveTowards(lockProgress, sightLocked ? 1f : 0f,
                Time.deltaTime * (sightLocked ? 1.5f : 2.2f));
            if (lockProgress >= .99f && !playedLockBeep && Time.time >= nextLockBeep && Player != null)
            {
                NavalAudio.PlayAt(lockClip, Player.transform.position, .35f, 180f);
                playedLockBeep = true;
                nextLockBeep = Time.time + 2.5f;
            }
            if (lockProgress < .2f) playedLockBeep = false;
            if (DeckWalking)
            {
                Vector3 step=(Vector3.right*NavalInput.Steer+Vector3.forward*NavalInput.Throttle).normalized;
                deckWalkLocal += step*Time.deltaTime*5.2f;
                deckWalkLocal.x=Mathf.Clamp(deckWalkLocal.x,-4.8f,4.8f);
                deckWalkLocal.z=Mathf.Clamp(deckWalkLocal.z,-35f,37f);
                if(step.sqrMagnitude>.05f && Time.time>nextFootstep)
                {
                    nextFootstep=Time.time+.53f;
                    NavalAudio.PlayAt(deckFootstepClip,Player.transform.TransformPoint(deckWalkLocal),.50f,40f);
                }
            }
            if (NavalInput.Fire && !paused && Time.time>=nextMissileTime && missileAmmo>0)
            {
                // Hold LMB/RT for consecutive shots. Both scoped and unscoped fire use camera bore-sight.
                nextMissileTime=Time.time + playerSalvoSeconds;
                missileAmmo--;
                firedMissiles++;
                Player.FireMissile(aimedShip, true);
            }
            if (flashHit && Time.time>flashTime) flashHit=false;
            if (gameCamera!=null)
            {
                var therm=gameCamera.GetComponent<NavalThermal>();
                if(therm!=null) therm.active=thermal;
            }
        }
        private void LateUpdate()
        {
            if (Player==null || gameCamera==null || !Playing) return;
            Vector3 shipPos=Player.transform.position;
            if (DeckWalking && !thermal && !NavalInput.ScopeHeld)
            {
                Vector3 deckPosition=Player.transform.TransformPoint(deckWalkLocal);
                Quaternion deckRot=Player.transform.rotation*Quaternion.Euler(camPitch*.65f,camYaw,0f);
                gameCamera.transform.position=deckPosition;
                gameCamera.transform.rotation=Quaternion.Slerp(gameCamera.transform.rotation,deckRot,Time.deltaTime*8f);
                gameCamera.fieldOfView=Mathf.Lerp(gameCamera.fieldOfView,76f,Time.deltaTime*7f);
            }
            else if (cameraMode==1 || thermal || NavalInput.ScopeHeld)
            {
                Vector3 camPos = Player.transform.TransformPoint(new Vector3(0f,14f,29f));
                Quaternion rotation=Player.transform.rotation*Quaternion.Euler(camPitch*.6f,camYaw,0f);
                // Do not automatically pull the camera to a TAB-selected enemy.
                // The player's reticle position is the actual missile aiming direction.
                gameCamera.transform.position=camPos;
                gameCamera.transform.rotation=Quaternion.Slerp(gameCamera.transform.rotation,rotation,Time.deltaTime*9f);
                gameCamera.fieldOfView=Mathf.Lerp(gameCamera.fieldOfView,(thermal || NavalInput.ScopeHeld)?opticsFov[zoomIndex]:67f,Time.deltaTime*9f);
            }
            else
            {
                // The chase camera orbits around the player ship, NEVER an unanchored world point.
                // No positional smoothing: 200m/s arcade mode otherwise leaves the ship behind.
                Quaternion orbit=Player.transform.rotation*Quaternion.Euler(camPitch,camYaw,0f);
                Vector3 desired=shipPos + Vector3.up*25f - orbit*Vector3.forward*130f;
                Vector3 lookAt=shipPos + Vector3.up*12f;
                gameCamera.transform.position=desired;
                gameCamera.transform.rotation=Quaternion.LookRotation((lookAt-desired).normalized,Vector3.up);
                gameCamera.fieldOfView=Mathf.Lerp(gameCamera.fieldOfView,68f,Time.deltaTime*5f);
            }
            UpdateSightSolution();
        }

        // Camera centre drives the scope, displayed range and launching direction.
        // A TAB-selected enemy is radar information, not an invisible aim-assist.
        private void UpdateSightSolution()
        {
            if (gameCamera==null) return;
            Ray ray=gameCamera.ViewportPointToRay(new Vector3(.5f,.5f,0f));
            pointOfAim=ray.GetPoint(maxEngagementRange);
            rangedDistance=maxEngagementRange;
            sightHasReturn=false;
            aimedShip=null;
            RaycastHit[] hits=Physics.RaycastAll(ray, maxEngagementRange, ~0, QueryTriggerInteraction.Ignore);
            float nearest=maxEngagementRange;
            foreach (RaycastHit hit in hits)
            {
                NavalShip ship=hit.collider.GetComponentInParent<NavalShip>();
                if (ship==Player) continue;
                if (hit.distance < nearest)
                {
                    nearest=hit.distance;
                    pointOfAim=hit.point;
                    rangedDistance=hit.distance;
                    sightHasReturn=true;
                    if (ship!=null && ship.alive && !ship.playerShip) aimedShip=ship;
                }
            }
            // Large hulls have narrow colliders at 20-30km. Use a small angular acquisition
            // cone around the REAL camera centre; never a free TAB-selected lock.
            if (aimedShip==null && enemies!=null)
            {
                float bestAngle=(thermal || NavalInput.ScopeHeld || cameraMode==1) ? .52f : .24f;
                foreach (NavalShip ship in enemies)
                {
                    if (ship==null || !ship.alive) continue;
                    Vector3 center=ship.transform.position + Vector3.up*6f;
                    Vector3 delta=center-ray.origin;
                    float range=delta.magnitude;
                    if (range > maxEngagementRange || Vector3.Dot(delta,ray.direction)<=0f) continue;
                    float angle=Vector3.Angle(ray.direction,delta);
                    if (angle < bestAngle)
                    {
                        bestAngle=angle;
                        aimedShip=ship;
                        pointOfAim=center;
                        rangedDistance=range;
                        sightHasReturn=true;
                    }
                }
            }
            estimatedHitChance=aimedShip==null?0f:PlayerHitChance(rangedDistance, lockProgress);
        }

        public Vector3 CameraBoresightDirection(Vector3 muzzle)
        {
            // Muzzle convergence: starts on the precise sight line, regardless of miss dispersion later.
            Vector3 d=pointOfAim-muzzle;
            if (d.sqrMagnitude < 1f) return gameCamera!=null ? gameCamera.transform.forward : Player.transform.forward;
            return d.normalized;
        }

        public static float PlayerHitChance(float distance,float lockStrength)
        {
            // HUD shows fictional seeker reliability. Fully locked cruise missiles can
            // track distant targets; the remaining uncertainty is from obstacles/motion.
            float rangeFactor = Mathf.Lerp(1f, .92f, Mathf.InverseLerp(18000f, 34000f, distance));
            return Mathf.Clamp01((.10f + .86f * lockStrength) * rangeFactor);
        }

        public bool AuthorizeEnemyLaunch(NavalShip attacker,float range)
        {
            if (!Playing || Player==null || !Player.alive || attacker==null) return false;
            if (gameTime<openingSafeSeconds || Time.time<nextFleetLaunch) return false;
            if (range < 18000f || range > 34000f) return false;
            nextFleetLaunch=Time.time+UnityEngine.Random.Range(fleetSalvoIntervalMin,fleetSalvoIntervalMax);
            return true;
        }

        public void ResolvePlayerMissile(Vector3 muzzle, out Vector3 destination, out NavalShip seeker, out float turnDegrees)
        {
            // The optical crosshair controls acquisition, not a TAB-selected target.
            // Once acquired the missile uses autonomous in-game terminal guidance.
            Ray ray = gameCamera != null
                ? gameCamera.ViewportPointToRay(new Vector3(.5f,.5f,0f))
                : new Ray(Player.transform.position,Player.transform.forward);
            destination = ray.GetPoint(maxEngagementRange);
            seeker = null;
            turnDegrees = 32f;
            bool hardLock = lockProgress >= .65f && aimedShip != null && aimedShip.alive;
            if (hardLock)
            {
                seeker = aimedShip;
                destination = aimedShip.transform.position + Vector3.up * 6f;
                turnDegrees = 95f;
            }
            // No artificial random shot dispersion: an unlocked missile travels along the scope ray.
        }

        public void ResolveEnemyMissile(Vector3 muzzle,NavalShip target,out Vector3 destination,out NavalShip seeker,out float turnDegrees)
        {
            float range=target==null?1500f:Vector3.Distance(muzzle,target.transform.position);
            float p=Mathf.Lerp(.16f,.035f,Mathf.InverseLerp(18000f,34000f,range));
            bool tracking=target!=null && target.alive && UnityEngine.Random.value < p;
            seeker=tracking?target:null;
            turnDegrees=tracking?25f:15f;
            destination=target!=null?target.transform.position+Vector3.up*6f:muzzle+Vector3.forward*1000f;
            if (!tracking && target!=null)
            {
                float miss=UnityEngine.Random.Range(850f,2500f)+range*.14f;
                destination+=target.transform.right*miss*(UnityEngine.Random.value>.5f?1f:-1f);
            }
        }

        public Vector3 AimDirection(Vector3 origin, NavalShip target)
        {
            if (target != null && target.alive)
            {
                Vector3 lead=target.transform.position + Vector3.up*4f + target.transform.forward*target.currentSpeed*.35f;
                return (lead-origin).normalized;
            }
            return gameCamera!=null ? gameCamera.transform.forward : Player.transform.forward;
        }
        public void HitConfirmed()
        {
            hitCount++;
            flashHit=true;
            flashTime=Time.time+.22f;
        }
        public void RegisterKill(NavalShip ship)
        {
            kills++;
            if (kills>=targetKills)
            {
                gameWon=true;
                Playing=false;
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                NavalAudio.PlayAt(winClip, Player!=null?Player.transform.position:Vector3.zero,.65f,450f);
            }
        }
        public void PlayerLost()
        {
            gameLost=true; Playing=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            NavalAudio.PlayAt(sirenClip, Player!=null?Player.transform.position:Vector3.zero,1f,350f);
        }
        public void SelectNextTarget()
        {
            if (enemies==null) return;
            List<NavalShip> available=new List<NavalShip>();
            foreach(var e in enemies) if(e!=null && !e.playerShip && e.alive) available.Add(e);
            if(available.Count==0) { selectedTarget=null; lockProgress=0f; return; }
            available.Sort((a,b) => Vector3.Distance(Player.transform.position,a.transform.position).CompareTo(Vector3.Distance(Player.transform.position,b.transform.position)));
            int index=available.IndexOf(selectedTarget);
            selectedTarget=available[(index+1)%available.Count];
            lockProgress=0f;
            NavalAudio.PlayAt(lockClip,Player.transform.position,.25f,200f);
        }
        private void DeployLongRangeFleet()
        {
            if (Player == null || enemies == null) return;
            float[] ranges = { 22000f, 24000f, 26500f, 28000f, 30000f, 25000f, 29000f };
            float[] bearings = { 0f, -18f, 18f, -34f, 34f, -49f, 49f };
            int index = 0;
            foreach (NavalShip vessel in enemies)
            {
                if (vessel == null || vessel.playerShip) continue;
                int i = Mathf.Min(index, ranges.Length - 1);
                Vector3 heading = Player.transform.rotation * Quaternion.Euler(0f, bearings[i], 0f) * Vector3.forward;
                Vector3 position = Player.transform.position + heading * ranges[i];
                position.y = OceanWorld.Height(position) * .65f;
                vessel.transform.position = position;
                Vector3 facePlayer = Player.transform.position - position;
                facePlayer.y = 0f;
                if (facePlayer.sqrMagnitude > 1f)
                    vessel.transform.rotation = Quaternion.LookRotation(facePlayer.normalized, Vector3.up);
                index++;
            }
            Debug.Log($"NAVAL STRIKE V6: {index} ships at 22-30km; seeker guidance + ship-anchored camera active.");
        }

        private void CreateFarOceanVisual()
        {
            OceanWorld ocean = UnityEngine.Object.FindFirstObjectByType<OceanWorld>();
            if (ocean == null || ocean.transform.Find("V5 FAR OCEAN / 120KM VISUAL") != null) return;
            MeshRenderer original = ocean.GetComponentInChildren<MeshRenderer>();
            if (original == null) return;
            GameObject far = GameObject.CreatePrimitive(PrimitiveType.Plane);
            far.name = "V5 FAR OCEAN / 120KM VISUAL";
            far.transform.SetParent(ocean.transform, false);
            far.transform.localPosition = new Vector3(0f, -2f, 0f);
            far.transform.localScale = new Vector3(12000f, 1f, 12000f);
            MeshRenderer renderer = far.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Collider collider = far.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        public void RestartScene()
        {
            Time.timeScale=1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        private static Texture2D Solid(Color c)
        {
            Texture2D t=new Texture2D(1,1,TextureFormat.RGBA32,false); t.SetPixel(0,0,c); t.Apply(); return t;
        }
        private void Styles()
        {
            if(stylesBuilt) return;
            stylesBuilt=true;
            titleStyle=new GUIStyle(GUI.skin.label) {fontSize=34,fontStyle=FontStyle.Bold}; titleStyle.normal.textColor=cyan;
            hudStyle=new GUIStyle(GUI.skin.label) {fontSize=22,fontStyle=FontStyle.Bold}; hudStyle.normal.textColor=Color.white;
            smallStyle=new GUIStyle(GUI.skin.label) {fontSize=18}; smallStyle.normal.textColor=new Color(.83f,.95f,1f);
            tinyStyle=new GUIStyle(GUI.skin.label) {fontSize=15}; tinyStyle.normal.textColor=new Color(.65f,.86f,.95f);
            orangeStyle=new GUIStyle(GUI.skin.label) {fontSize=26,fontStyle=FontStyle.Bold}; orangeStyle.normal.textColor=new Color(1f,.68f,.21f);
            bigStyle=new GUIStyle(GUI.skin.label) {fontSize=72,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter}; bigStyle.normal.textColor=Color.white;
        }
        private void RectPanel(Rect r,Texture2D tex) {GUI.DrawTexture(r,tex,ScaleMode.StretchToFill);}
        private void OnGUI()
        {
            if (Player==null) return;
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1920f,Screen.height/1080f,1f));
            Styles();
            bool scoped = thermal || NavalInput.ScopeHeld || cameraMode == 1;
            if (scoped) DrawCircularScopeMask();
            RectPanel(new Rect(20,20,570,175),darkPanel);
            GUI.Label(new Rect(42,30,530,50),"NAVAL STRIKE  /  NORTH ATLANTIC",titleStyle);
            GUI.Label(new Rect(44,83,510,34),$"MISSION: DESTROY {targetKills} HOSTILE VESSELS   |   {kills}/{targetKills}",hudStyle);
            GUI.Label(new Rect(44,124,510,27),$"HULL {Mathf.CeilToInt(Player.hitPoints)} / {Mathf.CeilToInt(Player.maxHitPoints)}   |   SPEED {Player.currentSpeed:0} M/S",smallStyle);
            GUI.Label(new Rect(44,156,490,25),$"MISSILES: {missileAmmo}  |  SALVO {Mathf.Max(0f,nextMissileTime-Time.time):0.0}s",smallStyle);
            RectPanel(new Rect(25,209,560,105),darkPanel);
            GUI.Label(new Rect(45,217,490,31),"TACTICAL OBJECTIVE",orangeStyle);
            GUI.Label(new Rect(45,250,525,51),"Ships patrol 20-30 km away. Hold crosshair on hull for guidance.\nT = IR, Z/X = zoom. Guided missiles follow locked target.",smallStyle);
            RectPanel(new Rect(25,922,985,144),darkPanel);
            GUI.Label(new Rect(43,933,950,30),"W/S THROTTLE   A/D STEER    MOUSE AIM   LMB / RT FIRE   RMB / LT SCOPE",smallStyle);
            GUI.Label(new Rect(43,972,960,30),"MISSILES ONLY  |  TAB / Y RADAR    T / B THERMAL    Z/X / WHEEL / DPAD ZOOM",smallStyle);
            GUI.Label(new Rect(43,1009,960,30),"C / R3 CHASE / BRIDGE / DECK WALK     R / LB REPAIR     ESC / START PAUSE",smallStyle);
            if (DeckWalking) GUI.Label(new Rect(645,28,610,30),"ON DECK: WASD / LEFT STICK WALK  |  FOOTSTEPS",orangeStyle);
            GUI.Label(new Rect(1505,23,400,42),NavalInput.GamepadConnected?"GAMEPAD CONNECTED":"KEYBOARD / MOUSE",smallStyle);
            // Radar
            RectPanel(new Rect(1520,725,375,325),radarBackground);
            GUI.Label(new Rect(1550,730,310,40),"SURFACE RADAR / 40 KM",orangeStyle);
            Vector2 center=new Vector2(1705,901);
            GUI.color=new Color(.2f,.65f,.7f,.55f);
            DrawLine(new Vector2(center.x-135,center.y),new Vector2(center.x+135,center.y),2);
            DrawLine(new Vector2(center.x,center.y-117),new Vector2(center.x,center.y+117),2);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(center.x-6,center.y-6,12,12),Texture2D.whiteTexture);
            if(enemies!=null)
            {
                foreach(var e in enemies)
                {
                    if(e==null || !e.alive || e.playerShip) continue;
                    Vector3 local=Player.transform.InverseTransformPoint(e.transform.position);
                    Vector2 dot=new Vector2(local.x, -local.z)*(118f/40000f);
                    if(dot.magnitude>118) continue;
                    GUI.color=e==selectedTarget?new Color(1f,.8f,.20f):new Color(1f,.3f,.2f);
                    GUI.DrawTexture(new Rect(center.x+dot.x-5,center.y+dot.y-5,10,10),Texture2D.whiteTexture);
                }
            }
            GUI.color=Color.white;
            if(selectedTarget!=null && selectedTarget.alive)
            {
                float distance=Vector3.Distance(Player.transform.position,selectedTarget.transform.position);
                RectPanel(new Rect(1253,28,630,147),darkPanel);
                GUI.Label(new Rect(1270,35,590,39),"TRACKING: "+selectedTarget.vesselName,orangeStyle);
                GUI.Label(new Rect(1270,80,560,31),$"RANGE: {distance/1000f:0.0} KM  |  TARGET INTEGRITY: {selectedTarget.HealthRatio*100:0}%",hudStyle);
                GUI.Label(new Rect(1270,120,560,25),"SEEKER: "+(lockProgress>=.65f && aimedShip!=null?"GUIDED / READY":"AIM + HOLD 0.5s TO LOCK"),smallStyle);
                if (gameCamera!=null)
                {
                    Vector3 screen=gameCamera.WorldToScreenPoint(selectedTarget.transform.position + Vector3.up * 9f);
                    if(screen.z>0)
                    {
                        Vector2 s=new Vector2(screen.x/Screen.width*1920f,(Screen.height-screen.y)/Screen.height*1080f);
                        GUI.color=thermal?Color.white:cyan;
                        DrawBracket(s,Mathf.Clamp(28000f/distance,6f,16f));
                        GUI.color=Color.white;
                        GUI.Label(new Rect(s.x+30,s.y-63,300,28),$"{selectedTarget.vesselName} / {distance/1000f:0.0}KM",tinyStyle);
                    }
                }
            }
            if(flashHit) GUI.Label(new Rect(906,475,200,48),"HIT CONFIRMED",orangeStyle);
            if (thermal)
            {
                GUI.Label(new Rect(746,37,500,40),"THERMAL OPTICS / WHITE HOT",orangeStyle);
                GUI.Label(new Rect(793,80,460,28),"IR SENSOR  |  ACTIVE LASER RANGEFINDER",smallStyle);
            }
            DrawTacticalReticle(scoped);
            if(paused || gameWon || gameLost)
            {
                RectPanel(new Rect(420,260,1080,455),darkPanel);
                string headline=paused?"MISSION PAUSED":gameWon?"MISSION ACCOMPLISHED":"MISSION FAILED";
                GUI.Label(new Rect(450,300,1020,105),headline,bigStyle);
                GUI.Label(new Rect(635,440,650,42),$"ENEMY VESSELS DESTROYED: {kills}/{targetKills}",hudStyle);
                GUI.Label(new Rect(605,485,800,38),"CONFIRMED HITS: "+hitCount+"     MISSILES LAUNCHED: "+firedMissiles,hudStyle);
                GUI.Label(new Rect(590,580,790,42),paused?"PRESS ESC / START TO RESUME":"PRESS ENTER / A TO RESTART",orangeStyle);
            }
            GUI.matrix=old;
        }
        private void DrawTacticalReticle(bool scoped)
        {
            Vector2 c = new Vector2(960f, 540f);
            if (scoped)
            {
                GUI.color = new Color(.92f, .18f, .13f, 1f);
                // A minimal, perfectly centered red crosshair inspired by the supplied reference.
                FillRect(926f, 539f, 29f, 2f);
                FillRect(965f, 539f, 29f, 2f);
                FillRect(959f, 505f, 2f, 30f);
                FillRect(959f, 545f, 2f, 30f);
                FillRect(957f, 537f, 6f, 6f);
                GUI.color = Color.white;

                // If the optic is not yet on a hull, still show selected radar target range.
                // This is labelled RADAR (not a laser return) so the player can decide where to aim.
                float displayedRange = aimedShip != null ? rangedDistance :
                    (selectedTarget != null && selectedTarget.alive && Player != null ?
                    Vector3.Distance(Player.transform.position, selectedTarget.transform.position) : rangedDistance);
                float left = 1113f;
                float top = 404f;
                float bottom = 668f;
                GUI.color = new Color(.84f, .91f, .87f, .93f);
                FillRect(left, top, 2f, bottom - top);
                for (int km = 0; km <= 40; km += 5)
                {
                    float y = Mathf.Lerp(bottom, top, km / 40f);
                    FillRect(left - (km % 10 == 0 ? 18f : 11f), y, (km % 10 == 0 ? 18f : 11f), 2f);
                    GUI.Label(new Rect(left + 10, y - 12f, 80f, 22f), $"{km:00} km", tinyStyle);
                }
                GUI.color = new Color(1f, .63f, .2f);
                float marker = Mathf.Lerp(bottom, top, Mathf.Clamp01(displayedRange / 40000f));
                FillRect(left - 25f, marker - 2f, 33f, 4f);
                GUI.color = Color.white;
                GUI.Label(new Rect(758, 764, 430, 32), $"{(aimedShip != null ? "LASER" : "RADAR")} RANGE: {displayedRange/1000f:0.00} KM", hudStyle);
                GUI.Label(new Rect(758, 801, 425, 29), $"LOCK: {lockProgress*100f:0}%  |  {(lockProgress>=.65f && aimedShip!=null ? "AUTO GUIDANCE READY" : "HOLD CROSSHAIR ON HULL")}", smallStyle);
                GUI.Label(new Rect(790, 838, 375, 25),
                    $"ZOOM {opticsLabels[zoomIndex]}  |  {(aimedShip != null ? "TARGET IN SIGHT" : "SEARCH")}", tinyStyle);
            }
            else
            {
                GUI.color = cyan;
                FillRect(950f, 539f, 20f, 2f);
                FillRect(959f, 530f, 2f, 20f);
                GUI.color = Color.white;
            }
        }

        private void FillRect(float x, float y, float w, float h)
        {
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }

        private void DrawCircularScopeMask()
        {
            if (scopeVignette == null) BuildCircularScopeMask();
            // Compensate for the Game tab aspect ratio so the optic remains ROUND,
            // even in a wide/maximized Unity Game view (not stretched to an ellipse).
            float scaleX = Mathf.Max(.01f, Screen.width / 1920f);
            float scaleY = Mathf.Max(.01f, Screen.height / 1080f);
            float lensW = Mathf.Min(950f, 700f * scaleY / scaleX);
            float lensLeft = 960f - lensW * .5f;
            float lensRight = 960f + lensW * .5f;
            GUI.color = Color.black;
            FillRect(0f, 0f, 1920f, 190f);
            FillRect(0f, 890f, 1920f, 190f);
            FillRect(0f, 190f, lensLeft, 700f);
            FillRect(lensRight, 190f, 1920f - lensRight, 700f);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(lensLeft, 190f, lensW, 700f), scopeVignette);
        }

        private void BuildCircularScopeMask()
        {
            const int size = 512;
            scopeVignette = new Texture2D(size, size, TextureFormat.RGBA32, false);
            scopeVignette.name = "V5 Circular scope vignette";
            scopeVignette.wrapMode = TextureWrapMode.Clamp;
            scopeVignette.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * .5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(231f, 244f, d));
                    // Fully opaque black outside the optic, transparent inside it.
                    pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
                }
            }
            scopeVignette.SetPixels(pixels);
            scopeVignette.Apply(false, false);
        }

        private void DrawBracket(Vector2 p,float s)
        {
            float a=s*.5f, b=Mathf.Min(17f,s*.28f);
            DrawLine(new Vector2(p.x-a,p.y-a),new Vector2(p.x-a+b,p.y-a),2);
            DrawLine(new Vector2(p.x-a,p.y-a),new Vector2(p.x-a,p.y-a+b),2);
            DrawLine(new Vector2(p.x+a,p.y-a),new Vector2(p.x+a-b,p.y-a),2);
            DrawLine(new Vector2(p.x+a,p.y-a),new Vector2(p.x+a,p.y-a+b),2);
            DrawLine(new Vector2(p.x-a,p.y+a),new Vector2(p.x-a+b,p.y+a),2);
            DrawLine(new Vector2(p.x-a,p.y+a),new Vector2(p.x-a,p.y+a-b),2);
            DrawLine(new Vector2(p.x+a,p.y+a),new Vector2(p.x+a-b,p.y+a),2);
            DrawLine(new Vector2(p.x+a,p.y+a),new Vector2(p.x+a,p.y+a-b),2);
        }
        private void DrawLine(Vector2 a,Vector2 b,float width)
        {
            // Reticle, target brackets and radar use only axis-aligned strokes.
            // GUIUtility.RotateAroundPivot caused misaligned streaks under scaled Game views.
            if (Mathf.Abs(a.y - b.y) < .01f)
            {
                FillRect(Mathf.Min(a.x,b.x), a.y - width*.5f, Mathf.Abs(b.x-a.x), width);
            }
            else if (Mathf.Abs(a.x - b.x) < .01f)
            {
                FillRect(a.x - width*.5f, Mathf.Min(a.y,b.y), width, Mathf.Abs(b.y-a.y));
            }
        }
    }
}
