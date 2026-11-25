using UnityEngine;

public class ActiveEffect : MonoBehaviour
{
    protected float duration;
    protected float timer;
    private GameObject uiObject;

    public Effect Effect { get; private set; }
    public GameObject VisualObject { get; set; }
    
    protected void Initialize(Effect effect, GameObject uiObject = null, GameObject visualObject = null)
    {
        duration = effect.Duration;
        this.uiObject = uiObject;
        Effect = effect;
        VisualObject = visualObject;
        timer = 0f;
    }

    protected virtual void Tick(float deltaTime) { }

    protected virtual void Update()
    {
        timer += Time.deltaTime;

        Tick(Time.deltaTime);

        if (timer >= duration)
        {
            var expiredEffect = Effect;
            Effect = null;
            expiredEffect?.Expire(gameObject);
            Destroy(this);
        }
    }

    protected virtual void OnDestroy()
    {
        if (uiObject != null)
            Destroy(uiObject);
        if (VisualObject != null)
            Destroy(VisualObject);
    }
}
