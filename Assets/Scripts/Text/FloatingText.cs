using System.Globalization;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class FloatingText : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI floatingTextTMP;
    [SerializeField] private TMP_FontAsset boostFont;

    private void Start()
    {
        var offsetX = Random.Range(-.5f, .5f);
        var offsetY = Random.Range(-.2f, .2f);

        transform.position += new Vector3(offsetX, offsetY, 0f);
    }

    public void SetDamageText(float damage)
    {
        floatingTextTMP.color = Color.red;
        floatingTextTMP.text = damage.ToString(CultureInfo.InvariantCulture);
    }
    
    public void SetHealText(float healAmount)
    {
        floatingTextTMP.color = Color.green;
        floatingTextTMP.text = healAmount.ToString(CultureInfo.InvariantCulture);
    }
    
    public void SetManaText(float manaAmount)
    {
        floatingTextTMP.color = Color.blue;
        floatingTextTMP.text = manaAmount.ToString(CultureInfo.InvariantCulture);
    }

    public void SetFloatingWarningText(string text)
    {
        floatingTextTMP.color = Color.yellow;
        floatingTextTMP.text = text;
    }
    
    public void SetFloatingErrorText(string text)
    {
        floatingTextTMP.color = Color.red;
        floatingTextTMP.text = text;
    }
    
    public void SetFloatingGoldText(string text)
    {
        floatingTextTMP.color = Color.gold;
        floatingTextTMP.text = text;
    }
    
    public void SetFloatingText(string text)
    {
        floatingTextTMP.text = text;
    }

    public void SetBoostText(string text)
    {
        if (boostFont != null)
            floatingTextTMP.font = boostFont;

        floatingTextTMP.color = Color.gold;
        floatingTextTMP.textWrappingMode = TextWrappingModes.NoWrap;
        floatingTextTMP.raycastTarget = false;

        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLocalizedText(floatingTextTMP, text);
        else
            floatingTextTMP.text = text;

        var animator = GetComponent<Animator>();
        if (animator != null)
            animator.speed = 0.65f;
    }

    public void DestroyText()
    {
        Destroy(gameObject);
    }
}
