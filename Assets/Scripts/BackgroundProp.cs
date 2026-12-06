using UnityEngine;

// A big landmark drawn in the level's background (Resources/Props: <Name>Off.png and <Name>On.png).
// While playing it shows the dark "Off" drawing; when the level is won the lit "On" drawing fades in.
// Both drawings are full 1920 x 1080 frames, so they sit exactly over the "Background Back" layer,
// behind the dark pines of "Background Front".
public class BackgroundProp : MonoBehaviour
{
    const string BackName = "Background Back", FrontName = "Background Front";
    const int FrontOrder = -98; // the front layer moves up, so the two drawings fit between it and the back layer

    [SerializeField] float fadeSeconds = 1f;

    public float FadeSeconds => fadeSeconds;

    SpriteRenderer on;
    float lit;
    bool lighting;

    // Adds the prop to the current level. Does nothing if the name is empty or the drawings are missing.
    public static BackgroundProp Spawn(string propName)
    {
        if (string.IsNullOrEmpty(propName)) return null;
        var back = GameObject.Find(BackName);
        var off = ArtSprites.Get("Props/" + propName + "Off", 19.2f, new Vector2(0.5f, 0.5f));
        var onSprite = ArtSprites.Get("Props/" + propName + "On", 19.2f, new Vector2(0.5f, 0.5f));
        if (!back || !off || !onSprite || !back.TryGetComponent(out SpriteRenderer backRenderer)) return null;

        var go = new GameObject("Background Prop");
        go.transform.SetPositionAndRotation(back.transform.position, back.transform.rotation);
        go.transform.localScale = back.transform.lossyScale;

        var prop = go.AddComponent<BackgroundProp>();
        Draw(go.transform, "Off", off, backRenderer, 1, 1f);
        prop.on = Draw(go.transform, "On", onSprite, backRenderer, 2, 0f);

        var front = GameObject.Find(FrontName);
        if (front && front.TryGetComponent(out SpriteRenderer frontRenderer)) frontRenderer.sortingOrder = FrontOrder;
        return prop;
    }

    static SpriteRenderer Draw(Transform parent, string name, Sprite sprite, SpriteRenderer like, int order, float alpha)
    {
        var art = ArtLayer.Add(parent, like, name);
        art.sprite = sprite;
        art.sortingOrder = like.sortingOrder + order; // Back is -101: Off -100, On -99
        art.color = new Color(1f, 1f, 1f, alpha);
        return art;
    }

    // Lights the prop up: the "On" drawing fades in over the dark one.
    public void Light() => lighting = true;

    void Update()
    {
        if (!lighting || lit >= 1f) return;
        lit = Mathf.Min(1f, lit + Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
        on.color = new Color(1f, 1f, 1f, lit);
    }
}
