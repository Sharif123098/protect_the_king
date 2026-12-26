using ProtectTheKing;
using UnityEngine;

/// The commander's own legs and eyes. He walks as fast as his escort, only running is faster, and his body has weight.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public Camera playerCamera;
    public float lookSpeed = 2f;
    [HideInInspector] public bool seated; // on the king's carriage, which moves him: here he only looks around

    const float Tall = 2, Low = 1.25f, Creep = 1.1f, Gravity = 11.5f, JumpHeight = 0.48f, LookUp = 85, LookDown = 70;

    /// Steps taken so far; the fraction is how far he is in the present one.
    public float Steps { get; private set; }
    public bool Crouching { get; private set; }
    public bool Running { get; private set; }

    /// Stands in for the keys in tests: right, ahead, and whether he runs or jumps.
    public static Vector2 TestPush;
    public static bool TestRun, TestJump;

    CharacterController body;
    Vector3 going, eyeHome;
    float up, look, landedAt = -1, dip, dipSpeed, breath = 1, matched = 1, swing;
    bool grounded = true, winded;

    void Start()
    {
        body = GetComponent<CharacterController>();
        eyeHome = playerCamera.transform.localPosition;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (seated)
        {
            going = Vector3.zero;
            up = 0;
            grounded = true;
            Running = false;
            Crouch(false, dt);
            return; // OnDeck does the rest once the carriage has moved him
        }

        var wish = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) + TestPush;
        if (wish.sqrMagnitude > 1) wish.Normalize();
        Crouch(Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.LeftControl), dt);
        Running = (Input.GetKey(KeyCode.LeftShift) || TestRun) && wish.y > 0.3f && !Crouching && !winded;
        // Long running takes his breath; he gets it back while he walks.
        breath = Mathf.Clamp01(breath + (Running ? -dt / 14 : dt / 7));
        if (breath <= 0 && !winded) { winded = true; Sounds.Play(Noise.Breath, 0.8f); }
        if (breath > 0.35f) winded = false;

        Vector3 way = transform.right * wish.x + transform.forward * wish.y;
        Vector3 wanted = way * (Speed(way, dt) * (wish.y < -0.1f ? 0.72f : Mathf.Abs(wish.x) > 0.8f ? 0.86f : 1));
        // Weight: it takes a step to get going and to stop, and in the air there is little to push against.
        if (Time.time < landedAt + 0.22f) wanted *= 0.55f;
        going = Vector3.MoveTowards(going, wanted, dt * (!grounded ? 1.5f : wanted.sqrMagnitude > going.sqrMagnitude ? 8 : 11));

        if (grounded)
        {
            up = -2.5f; // keeps him on the ground downhill
            if ((Input.GetButtonDown("Jump") || TestJump) && !Crouching && Time.time > landedAt + 0.35f) { up = Mathf.Sqrt(2 * Gravity * JumpHeight); dipSpeed = -0.5f; }
        }
        else up -= Gravity * dt;

        body.Move((going + Vector3.up * up) * dt);
        bool now = body.isGrounded;
        if (now && !grounded)
        {
            landedAt = Time.time;
            dipSpeed = -Mathf.Clamp(-up * 0.28f, 0.3f, 2.2f); // the knees give
        }
        else if (!now && grounded && up < 0) up = 0; // walks over an edge
        if ((body.collisionFlags & CollisionFlags.Above) != 0 && up > 0) up = 0;
        grounded = now;

        float pace = grounded ? new Vector2(body.velocity.x, body.velocity.z).magnitude : 0;
        Steps += pace * dt / (0.52f + 0.13f * pace); // longer steps when faster
        Bob(pace, dt);
        Look(dt);
    }

    /// He walks about on the carriage. Called by it in every frame.
    public void OnDeck(float pace, float dt)
    {
        Steps += pace * dt / (0.52f + 0.13f * pace);
        Bob(pace, dt);
        Look(dt);
    }

    /// Beside the escort he falls into its step, as one does.
    float Speed(Vector3 way, float dt)
    {
        if (way.sqrMagnitude < 0.01f) return 0;
        float ground = Pace.At(transform.position + Vector3.down, way);
        if (Running) return Pace.Run * ground;
        if (Crouching) return Creep * ground;
        var king = King.Instance;
        float with = 1;
        if (king != null && (king.Position - transform.position).sqrMagnitude < 20 * 20)
        {
            Vector3 his = king.Velocity;
            if (his.sqrMagnitude > 1 && Vector3.Dot(his.normalized, way) > 0.5f) with = Mathf.Clamp(his.magnitude / Pace.Walk / ground, 0.8f, 1.3f);
        }
        matched = Mathf.MoveTowards(matched, with, dt * 0.6f);
        return Pace.Walk * matched * ground;
    }

    /// The feet stay where they are, the head goes down.
    void Crouch(bool wants, float dt)
    {
        if (!wants && Crouching && Physics.SphereCast(transform.position + Vector3.up * (body.height - 1.4f), 0.3f, Vector3.up, out _, Tall - body.height + 0.1f, ~(1 << 2), QueryTriggerInteraction.Ignore)) wants = true;
        Crouching = wants;
        float height = Mathf.MoveTowards(body.height, wants ? Low : Tall, dt * 4.5f);
        if (Mathf.Approximately(height, body.height)) return;
        body.height = height;
        body.center = new Vector3(0, (height - Tall) * 0.5f, 0);
    }

    /// The head rises over the standing leg and sinks between two steps, twice as often as it sways from side to side.
    void Bob(float pace, float dt)
    {
        swing = Mathf.MoveTowards(swing, Mathf.Clamp01(pace / 1.2f), dt * 4);
        dipSpeed += (-dip * 190 - dipSpeed * 17) * Mathf.Min(dt, 0.03f);
        dip += dipSpeed * Mathf.Min(dt, 0.03f);
        float size = swing * (Running ? 1.6f : 1), step = Steps * Mathf.PI;
        var bob = new Vector3(Mathf.Sin(step) * 0.016f, -Mathf.Abs(Mathf.Cos(step)) * 0.034f + 0.017f, 0) * size;
        playerCamera.transform.localPosition = eyeHome + bob + Vector3.up * (Mathf.Clamp(dip, -0.22f, 0.05f) + body.height - Tall);
    }

    void Look(float dt)
    {
        look = Mathf.Clamp(look - Input.GetAxis("Mouse Y") * lookSpeed, -LookUp, LookDown);
        float roll = swing * Mathf.Sin(Steps * Mathf.PI) * 0.22f;
        playerCamera.transform.localRotation = Quaternion.Euler(look, 0, roll) * Feel.Turn();
        transform.rotation *= Quaternion.Euler(0, Input.GetAxis("Mouse X") * lookSpeed, 0);
    }
}
