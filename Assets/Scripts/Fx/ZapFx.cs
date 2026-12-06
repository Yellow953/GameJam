using UnityEngine;

// The zap when the two players touch (which loses the level): jagged lightning flickers between them and
// out from where they meet, with a flash and a burst of sparks, for about half a second. The Lose scene
// waits for it (LevelManager's Collide Delay). Delete this file (or revert its commit) to remove it.
public class ZapFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        LevelManager.PlayersCollided -= Spawn;
        LevelManager.PlayersCollided += Spawn;
    }

    static void Spawn(PlayerController a, PlayerController b)
    {
        var zap = new GameObject("Fx Zap").AddComponent<ZapFx>();
        zap.ends = new[] { BodyCentre(a), BodyCentre(b) };
    }

    // The middle of the drawn character: its art stands on the bottom of the collider circle.
    static Vector2 BodyCentre(PlayerController player)
    {
        var bounds = player.GetComponent<Collider2D>().bounds;
        return new Vector2(bounds.center.x, bounds.min.y + 0.55f);
    }

    const float Duration = 0.6f;    // a little longer than the Lose delay, so it never stops early
    const float Reshape = 0.045f;   // seconds between new bolt shapes (the flicker)
    const int Segments = 10;
    const int Branches = 4;         // short bolts out from the contact point, besides the two between the players
    static readonly Color Hot = new(0.75f, 0.95f, 1f), Violet = new(0.8f, 0.55f, 1f);

    static Sprite white;
    Vector2[] ends;
    Vector2 contact;
    LineRenderer[] bolts;
    ParticleSystem sparks;
    SpriteRenderer flash;
    Color[] colours;
    MaterialPropertyBlock block;
    float time, nextShape;

    void Start()
    {
        contact = (ends[0] + ends[1]) * 0.5f;
        transform.position = contact;
        block = new MaterialPropertyBlock();
        bolts = new LineRenderer[2 + Branches];
        colours = new Color[bolts.Length];
        for (int i = 0; i < bolts.Length; i++)
        {
            var line = new GameObject("Bolt").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = true;
            line.positionCount = Segments + 1;
            line.textureMode = LineTextureMode.Stretch;
            line.numCapVertices = 2;
            line.sharedMaterial = Fx.Energy;
            line.sortingOrder = 20;
            bolts[i] = line;
        }

        if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        flash = new GameObject("Flash").AddComponent<SpriteRenderer>();
        flash.transform.SetParent(transform, false);
        flash.sprite = white;
        flash.sharedMaterial = Fx.Glow;
        flash.sortingOrder = 19;

        sparks = Fx.Sparks(transform, 21);
        for (int i = 0; i < 40; i++)
            Fx.Emit(sparks, contact, Random.insideUnitCircle.normalized * Random.Range(2f, 8f), Random.value < 0.5f ? Hot : Violet,
                Random.Range(0.06f, 0.16f), Random.Range(0.2f, 0.5f));
        Shape();
    }

    void Update()
    {
        time += Time.deltaTime;
        if (time >= Duration)
        {
            Destroy(gameObject);
            return;
        }
        if (time >= nextShape) Shape();

        // Full strength, then fading over the last third; a big flash that shrinks back.
        float fade = Mathf.Clamp01((Duration - time) / (Duration * 0.35f));
        float k = time / Duration;
        flash.transform.localScale = Vector3.one * Mathf.Lerp(3.2f, 1.2f, Mathf.Sqrt(k));
        flash.color = new Color(Hot.r, Hot.g, Hot.b, (1f - k) * 0.9f);
        for (int i = 0; i < bolts.Length; i++)
        {
            bolts[i].GetPropertyBlock(block);
            block.SetColor("_Color", colours[i] * fade); // additive: darker is fainter
            bolts[i].SetPropertyBlock(block);
        }
    }

    // New jagged shapes for every bolt: two between the players, the rest out from the contact point.
    void Shape()
    {
        nextShape = time + Reshape;
        for (int i = 0; i < bolts.Length; i++)
        {
            Vector2 from, to;
            if (i < 2)
            {
                from = ends[0] + Random.insideUnitCircle * 0.25f;
                to = ends[1] + Random.insideUnitCircle * 0.25f;
            }
            else
            {
                from = contact;
                to = contact + Random.insideUnitCircle.normalized * Random.Range(0.7f, 1.5f);
            }
            float length = Vector2.Distance(from, to);
            Vector2 across = Vector2.Perpendicular((to - from).normalized);
            for (int s = 0; s <= Segments; s++)
            {
                float t = s / (float)Segments;
                float jag = s == 0 || s == Segments ? 0f : Random.Range(-1f, 1f) * length * 0.18f * Mathf.Sin(t * Mathf.PI);
                bolts[i].SetPosition(s, (Vector3)(Vector2.Lerp(from, to, t) + across * jag));
            }
            bool main = i < 2;
            bolts[i].widthMultiplier = (main ? 0.32f : 0.18f) * Random.Range(0.7f, 1.2f);
            bolts[i].GetPropertyBlock(block);
            colours[i] = (main ? Hot : Color.Lerp(Hot, Violet, Random.value)) * Random.Range(1.6f, 2.6f);
            block.SetColor("_Color", colours[i]);
            block.SetFloat("_Length", length);
            block.SetFloat("_Scroll", Random.Range(-12f, 12f));
            bolts[i].SetPropertyBlock(block);
        }
    }
}
