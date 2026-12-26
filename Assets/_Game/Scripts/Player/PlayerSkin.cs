using ShadowStrike.Progress;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Swaps the player's model for the skin it wears. It wakes before everything else on the player, which
    /// all look for their renderers, bones and swords when they wake.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerSkin : MonoBehaviour
    {
        [Tooltip("In the order of SkinShop.Names. The first is the model already in place.")]
        [SerializeField] private GameObject[] models = new GameObject[0];

        private void Awake()
        {
            PlayerController player = GetComponent<PlayerController>();
            Wear(player, SkinShop.Worn);
            // As built the models hold the steel katana. Endless changes this for the weapon picked.
            PlayerSwords.Show(player.Visual, PlayerSwords.Katana, SkinShop.LightBlades);
        }

        private void Wear(PlayerController player, int skin)
        {
            if (skin <= 0 || skin >= models.Length || models[skin] == null) return;
            Transform old = player.Visual != null ? player.Visual.Find("CharacterModel") : null;
            if (old == null) return;

            GameObject model = Instantiate(models[skin], player.Visual);
            model.name = old.name;
            DestroyImmediate(old.gameObject); // at once, or those that wake after this would find both
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = gameObject.layer;
            player.UseModel(model.GetComponent<Animator>());
        }
    }
}
