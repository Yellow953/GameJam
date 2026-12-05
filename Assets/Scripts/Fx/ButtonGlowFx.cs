using UnityEngine;
using UnityEngine.SceneManagement;

// A soft warm glow around a button while it's held down. Adds itself to every button as a level loads.
// Delete this file (or revert its commit) to remove it.
public class ButtonGlowFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        foreach (var plate in Fx.InScene<PressurePlate>(scene))
            if (!plate.GetComponent<ButtonGlowFx>()) plate.gameObject.AddComponent<ButtonGlowFx>();
    }

    static Sprite white;
    static readonly Color Warm = new(1f, 0.85f, 0.4f);

    PressurePlate plate;
    SpriteRenderer glow;
    float strength;

    void Start()
    {
        plate = GetComponent<PressurePlate>();
        if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        glow = new GameObject("Fx Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        glow.transform.localScale = new Vector3(2.4f, 1.0f, 1f);
        glow.sprite = white;
        glow.sharedMaterial = Fx.Glow;
        glow.sortingOrder = 1;
        glow.enabled = false;
    }

    void Update()
    {
        strength = Mathf.MoveTowards(strength, plate.IsPressed ? 1f : 0f, 5f * Time.deltaTime);
        glow.enabled = strength > 0f;
        float breathe = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
        glow.color = new Color(Warm.r, Warm.g, Warm.b, strength * breathe * 0.9f);
    }
}
