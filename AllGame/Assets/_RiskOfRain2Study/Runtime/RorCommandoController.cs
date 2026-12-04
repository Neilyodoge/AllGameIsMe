using UnityEngine;

namespace RiskOfRainStudy
{
    /// <summary>Local training controls. Numeric defaults are from CommandoBody / FirePistol2 / ccpStandard.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class RorCommandoController : MonoBehaviour
    {
        public Camera view;
        public Transform model, chest, muzzleLeft, muzzleRight;
        public Animator animator;
        public RorTrainingTarget target;
        public RorTrainingEffects effects;
        public Font chineseFont;
        [Header("原版基础参数")]
        public float moveSpeed = 7, acceleration = 80, sprintMultiplier = 1.45f, jumpPower = 15, gravity = 30;
        public float shotInterval = .15f, damage = 12, bulletRadius = .1f, range = 200;
        // Source camera offset 1.37 is measured from Body; ModelBase is 0.898 below Body.
        public float cameraDistance = 8.18f, pivotHeight = 2.268f, minPitch = -70, maxPitch = 70, sensitivity = 2;
        public float rollDuration = .4f, rollCooldown = 4, rollStartMultiplier = 5, rollEndMultiplier = 2.5f;
        [Header("训练场设置")]
        public LayerMask collisionMask = ~(1 << 2);
        public Vector3 spawnPosition;
        public float initialYaw, initialPitch = 8;
        public float fallResetDepth = 40;
        [HideInInspector] public bool externalControl;
        [HideInInspector] public Vector2 testMove;
        [HideInInspector] public bool testSprint, testFire;
        public int ShotsFired { get; private set; }
        public int Hits { get; private set; }
        public float CameraDistance { get; private set; }
        public float VerticalSpeed => verticalSpeed;
        public bool Grounded => motor && motor.isGrounded;
        public bool Rolling => rollRemaining > 0;
        public float RollReadyIn => Mathf.Max(0, nextRoll - Time.time);
        public string LastMuzzle { get; private set; }
        public Vector3 LastHitPoint { get; private set; }
        public string LastHitObject { get; private set; }
        private CharacterController motor;
        private Vector3 velocity, rollDirection, smoothPivot;
        private float verticalSpeed, yaw, pitch, nextShot, nextRoll, rollRemaining, recoil, lastHitTime = -10;
        private bool rightHand, captured, cameraInitialized, sprinting, jumpRequested, rollRequested;
        private string bodyState;
        private GUIStyle label, title, number;
        private readonly RaycastHit[] castHits = new RaycastHit[32];

        private void Awake()
        {
            motor = GetComponent<CharacterController>(); yaw = initialYaw; pitch = initialPitch;
            if (spawnPosition == Vector3.zero) spawnPosition = transform.position;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void Update()
        {
            if (!externalControl)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) ReleaseCursor();
                if (!captured && Application.isFocused && Input.GetMouseButtonDown(0))
                { captured = true; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                if (captured)
                {
                    yaw += Input.GetAxisRaw("Mouse X") * sensitivity;
                    pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, minPitch, maxPitch);
                    if (Input.GetKeyDown(KeyCode.Space)) RequestJump();
                    if (Input.GetKeyDown(KeyCode.LeftShift)) RequestRoll();
                    if (Input.GetKeyDown(KeyCode.R)) ResetTraining();
                }
            }
            bool inputEnabled = externalControl || captured;
            Vector2 input = externalControl ? testMove : inputEnabled ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
            bool fire = externalControl ? testFire : captured && Input.GetMouseButton(0);
            sprinting = (externalControl ? testSprint : captured && Input.GetKey(KeyCode.LeftControl)) && !fire && input.y > .1f;
            float dt = Time.deltaTime;
            Vector3 wish = Quaternion.Euler(0, yaw, 0) * new Vector3(input.x, 0, input.y).normalized;
            if (rollRequested && Time.time >= nextRoll && !Rolling)
            {
                rollDirection = wish.sqrMagnitude > .01f ? wish : Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                rollRemaining = rollDuration; nextRoll = Time.time + rollCooldown;
                Vector3 local = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * rollDirection;
                SetBodyState(Mathf.Abs(local.x) > Mathf.Abs(local.z) ? local.x > 0 ? "RollRight" : "RollLeft" : local.z < 0 ? "RollBackward" : "RollForward", .03f);
            }
            rollRequested = false;
            if (Grounded && verticalSpeed < 0) verticalSpeed = -2;
            if (jumpRequested && Grounded && !Rolling) { verticalSpeed = jumpPower; SetBodyState("Jump", .04f); }
            jumpRequested = false;
            verticalSpeed -= gravity * dt;
            if (Rolling)
            {
                velocity = rollDirection * moveSpeed * Mathf.Lerp(rollEndMultiplier, rollStartMultiplier, rollRemaining / rollDuration);
                rollRemaining = Mathf.Max(0, rollRemaining - dt);
            }
            else velocity = Vector3.MoveTowards(velocity, wish * moveSpeed * (sprinting ? sprintMultiplier : 1), acceleration * dt);
            CollisionFlags flags = motor.Move((velocity + Vector3.up * verticalSpeed) * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((flags & CollisionFlags.Below) != 0 && verticalSpeed < 0) verticalSpeed = -2;
            if (transform.position.y < spawnPosition.y - fallResetDepth) Respawn();
            model.rotation = Quaternion.Slerp(model.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-18 * dt));
            if (!Rolling)
            {
                if (Grounded && verticalSpeed <= 0) SetBodyState(sprinting ? "Sprint" : "Move", .1f);
                else if (verticalSpeed < 0) SetBodyState("AirDown", .12f);
                else if (bodyState != "Jump" || animator.GetCurrentAnimatorStateInfo(0).normalizedTime > .8f) SetBodyState("AirUp", .1f);
            }
            Vector3 localVelocity = Quaternion.Inverse(model.rotation) * velocity / moveSpeed;
            animator.SetFloat("MoveX", localVelocity.x, .06f, dt); animator.SetFloat("MoveY", localVelocity.z, .06f, dt);
            if (fire && !Rolling && Time.time >= nextShot) Shoot();
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
        }

        private void LateUpdate()
        {
            if (chest && !Rolling && !sprinting) chest.rotation = Quaternion.AngleAxis(pitch * .75f, model.right) * chest.rotation;
            UpdateCamera(Time.deltaTime);
        }

        public void UpdateCamera(float dt)
        {
            Vector3 pivot = transform.position + Vector3.up * pivotHeight;
            if (!cameraInitialized) { smoothPivot = pivot; cameraInitialized = true; }
            smoothPivot = Vector3.Lerp(smoothPivot, pivot, 1 - Mathf.Exp(-25 * Mathf.Max(dt, .001f)));
            Quaternion rotation = Quaternion.Euler(pitch - recoil, yaw, 0);
            Vector3 backward = rotation * Vector3.back;
            float distance = cameraDistance;
            int count = Physics.SphereCastNonAlloc(smoothPivot, .18f, backward, castHits, distance, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!castHits[i].transform.IsChildOf(transform) && !(target && castHits[i].transform.IsChildOf(target.transform))) distance = Mathf.Min(distance, Mathf.Max(.12f, castHits[i].distance - .1f));
            CameraDistance = distance; view.transform.SetPositionAndRotation(smoothPivot + backward * distance, rotation);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, sprinting ? 66 : Rolling ? 61 : 60, 1 - Mathf.Exp(-8 * Mathf.Max(dt, .001f)));
        }

        public void RequestJump() => jumpRequested = true;
        public void RequestRoll() => rollRequested = true;
        public void AimAt(Vector3 point)
        {
            Vector3 d = point - (transform.position + Vector3.up * pivotHeight);
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, minPitch, maxPitch);
            model.rotation = Quaternion.Euler(0, yaw, 0); recoil = 0; cameraInitialized = false; UpdateCamera(1);
        }

        public bool Shoot()
        {
            if (Time.time < nextShot || Rolling) return false;
            nextShot = Time.time + shotInterval; rightHand = !rightHand;
            Transform muzzle = rightHand ? muzzleRight : muzzleLeft;
            LastMuzzle = rightHand ? "右枪" : "左枪";
            Vector3 start = muzzle.position;
            Ray aim = view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            Vector3 end = aim.GetPoint(range); RaycastHit hit;
            bool found = Cast(aim.origin, aim.direction, range, out hit);
            if (found) end = hit.point;
            // A camera may see around cover; the muzzle must have an unobstructed path too.
            Vector3 travel = end - start;
            if (Cast(start, travel.normalized, travel.magnitude + .02f, out var muzzleHit))
            { hit = muzzleHit; found = true; end = hit.point; }
            ShotsFired++; LastHitPoint = end; LastHitObject = found ? hit.collider.name : "未命中";
            if (found && hit.collider.TryGetComponent<RorTrainingTarget>(out var receiver) && receiver.ApplyHit(damage, end))
            { Hits++; lastHitTime = Time.time; }
            animator.Play(rightHand ? "FireRight" : "FireLeft", rightHand ? 2 : 1, 0);
            effects.Emit(start, end, found ? hit.normal : -aim.direction, found, muzzle);
            recoil = Mathf.Min(recoil + .55f, 1.5f);
            return true;
        }

        private bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
        {
            nearest = default; float best = float.PositiveInfinity;
            int count = Physics.SphereCastNonAlloc(origin, bulletRadius, direction, castHits, distance, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = castHits[i]; if (h.transform.IsChildOf(transform) || h.distance >= best) continue;
                best = h.distance; nearest = h;
            }
            return best < float.PositiveInfinity;
        }

        private void SetBodyState(string state, float blend)
        {
            if (bodyState == state) return; bodyState = state;
            animator.CrossFadeInFixedTime(state, blend, 0);
        }
        public void Teleport(Vector3 point)
        {
            motor.enabled = false; transform.position = point; motor.enabled = true;
            velocity = Vector3.zero; verticalSpeed = -2; rollRemaining = 0; cameraInitialized = false; Physics.SyncTransforms();
        }
        public void Respawn() { Teleport(spawnPosition); yaw = initialYaw; pitch = initialPitch; }
        public void ResetTraining() { Respawn(); target.ResetTarget(true); ShotsFired = Hits = 0; nextRoll = nextShot = 0; }
        private void OnApplicationFocus(bool focus) { if (!focus) ReleaseCursor(); }
        private void OnDisable() => ReleaseCursor();
        private void ReleaseCursor() { if (!captured) return; captured = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        private void OnGUI()
        {
            if (!view) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { font = chineseFont, fontSize = 17, normal = { textColor = Color.white } };
                title = new GUIStyle(label) { fontSize = 22 };
                number = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Matrix4x4 old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.Box(new Rect(20, 20, 390, 130), GUIContent.none);
            GUI.Label(new Rect(34, 26, 370, 32), "突击队员 · 远方栖木射击训练", title);
            GUI.Label(new Rect(34, 63, 360, 27), "双枪连射  /  基础伤害 12  /  无限弹药", label);
            GUI.Label(new Rect(34, 94, 360, 27), $"射击 {ShotsFired}    命中 {Hits}    累计伤害 {target.TotalDamage:0}", label);
            GUI.Label(new Rect(26, h - 78, 970, 28), "WASD 移动  ·  鼠标 转向  ·  左键 连射  ·  空格 跳跃  ·  左 Ctrl 奔跑", label);
            GUI.Label(new Rect(26, h - 48, 970, 28), $"左 Shift 翻滚  ·  R 重置训练  ·  Esc 释放鼠标    翻滚：{(RollReadyIn > 0 ? RollReadyIn.ToString("0.0") + " 秒" : "就绪")}", label);
            if (!captured && !externalControl) GUI.Label(new Rect(w * .5f - 230, h - 126, 460, 38), "点击游戏画面开始控制", number);
            float x = w * .5f, y = h * .5f; bool confirm = Time.time - lastHitTime < .15f;
            GUI.color = confirm ? new Color(1, .8f, .25f) : Color.white;
            GUI.DrawTexture(new Rect(x - 10, y - 1, 6, 2), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x + 4, y - 1, 6, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1, y - 10, 2, 6), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x - 1, y + 4, 2, 6), Texture2D.whiteTexture);
            if (confirm) GUI.Label(new Rect(x - 25, y - 26, 50, 50), "×", number);
            GUI.color = Color.white;
            target.DrawHud(view, scale, label, number);
            GUI.matrix = old;
        }
    }
}
