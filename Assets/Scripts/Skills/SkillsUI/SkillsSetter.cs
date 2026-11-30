using UnityEngine;

public class SkillsSetter : MonoBehaviour
{
    public Skill Skill { get; set; }

    public void SetQSkillBtn()
    {
        SkillsManager.Instance.EquipSkill(0, Skill);
    }

    public void SetESkillBtn()
    {
        SkillsManager.Instance.EquipSkill(1, Skill);
    }
}
