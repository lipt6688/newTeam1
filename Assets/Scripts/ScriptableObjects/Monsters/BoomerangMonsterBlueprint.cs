using UnityEngine;

namespace Vampire
{
    [CreateAssetMenu(fileName = "Boomerang Monster", menuName = "Blueprints/Monsters/Boomerang Monster", order = 1)]
    public class BoomerangMonsterBlueprint : MonsterBlueprint
    {
        [Header("Boomerang Monster")]
        public GameObject boomerangPrefab;
        public LayerMask targetLayer;
        public float boomerangDamage;
        public float boomerangAttackSpeed;
        public float range;
        public float throwRange;
        public float throwTime;
        [Tooltip("Boomerang hit damage × this (applied to boomerangDamage, or atk if damage is tiny). If ≤0, uses high default.")]
        public float boomerangDamageMultiplier = 0f;
    }
}
