using UnityEngine;

// A simple bot that plays the game. Only used to record the gameplay video
// (start the build with -autoplay or -capture). Normal play never uses it.
public class AutoPilot
{
    readonly PlayerCore core;
    float switchCooldown;
    float wanderTimer;
    Vector3 wanderTarget;

    public AutoPilot(PlayerCore core)
    {
        this.core = core;
    }

    // How a shard's path passes the CORE: how far ahead it is along its path,
    // and how close its path comes to the CORE (side distance).
    static void Measure(Shard s, Vector3 corePos, out float ahead, out float side, out Vector3 sideDir)
    {
        Vector3 sp = s.transform.position;
        sp.y = 0f;
        Vector3 toCore = corePos - sp;
        ahead = Vector3.Dot(s.Direction, toCore);
        Vector3 closest = sp + s.Direction * ahead;
        Vector3 offset = corePos - closest;
        side = offset.magnitude;
        sideDir = side > 0.01f ? offset / side : Vector3.Cross(Vector3.up, s.Direction);
    }

    public Vector2 GetMove()
    {
        Vector3 pos = core.transform.position;
        pos.y = 0f;
        Vector3 steer = Vector3.zero;

        foreach (Shard s in Object.FindObjectsByType<Shard>())
        {
            Measure(s, pos, out float ahead, out float side, out Vector3 sideDir);
            if (ahead < 0f || ahead > 8f || side > 2.2f) continue;

            float urgency = 1f - ahead / 8f;
            if (s.Color == core.CurrentColor)
                steer -= sideDir * urgency * 1.5f;   // matching: step into its path
            else
                steer += sideDir * urgency * 2.5f;   // wrong color: step out of its path
        }

        // Wander so it moves around the arena
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            wanderTimer = Random.Range(1f, 2.5f);
            wanderTarget = new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
        }
        steer += (wanderTarget - pos) * 0.15f;

        Vector2 move = new Vector2(steer.x, steer.z);
        if (move.sqrMagnitude > 1f) move.Normalize();
        return move;
    }

    public bool WantsSwitch()
    {
        switchCooldown -= Time.deltaTime;
        if (switchCooldown > 0f) return false;

        // Find the shard that will reach the CORE first and match its color
        Vector3 pos = core.transform.position;
        pos.y = 0f;
        Shard next = null;
        float soonest = 6f;
        foreach (Shard s in Object.FindObjectsByType<Shard>())
        {
            Measure(s, pos, out float ahead, out float side, out _);
            if (ahead > 0f && side < 1.4f && ahead < soonest)
            {
                soonest = ahead;
                next = s;
            }
        }

        if (next != null && next.Color != core.CurrentColor)
        {
            // Sometimes hesitate like a real player, so the recording shows hits too
            if (Random.value < 0.08f)
            {
                switchCooldown = 0.6f;
                return false;
            }
            switchCooldown = 0.12f;
            return true;
        }
        return false;
    }
}
