using DG.Tweening;
using UnityEngine;

namespace BalloonParty.UI.ClothRibbon
{
    /// <summary>
    ///     One more ribbon on a knot that already carries one: a line of its own with a ribbon and its writing, hung
    ///     below the others by a longer line. Whoever holds the knot simulates its cloth (<see cref="NewCloth" />)
    ///     and has it drawn (<see cref="Draw" />). Shows only while it has a line to say and its holder has room for
    ///     it (<see cref="Show" />). Its shadow is a graphic of its own elsewhere among the holder's, so it falls
    ///     under what holds the knot, and shows while this does.
    /// </summary>
    public class HangingRibbon : MonoBehaviour
    {
        [SerializeField] private SpringLineGraphic _line;
        [SerializeField] private ClothRibbonGraphic _ribbon;

        [Tooltip("The ribbon's shadow, drawing the same cloth; where the ribbon is, in the same space.")]
        [SerializeField] private ClothRibbonGraphic _ribbonShadow;

        [SerializeField] private ClothRibbonWriting _writing;

        [Tooltip("On this object, over the line, the ribbon and its writing: what fades in.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("The TextMeshPro sprite the line starts with, its whole tag: <sprite=\"CupIcons\" name=\"Gold\">.")]
        [SerializeField] private string _icon = string.Empty;

        [Tooltip("How long it takes to fade in when it comes to a knot already showing.")]
        [SerializeField] [Min(0f)] private float _fadeSeconds = 0.3f;

        [SerializeField] private RibbonClothSettings _cloth = new();

        private string _says;

        /// <summary>From the knot down to the bottom of the ribbon hanging from it.</summary>
        internal float Hang => _cloth.LineLength + _cloth.Height * 0.5f;

        /// <summary>Whether it has a line to say.</summary>
        internal bool Written => _says != null;

        private void OnEnable()
        {
            ShowShadow(true);
        }

        private void OnDisable()
        {
            DOTween.Kill(_group);
            _group.alpha = 1f;
            ShowShadow(false);
        }

        /// <summary>The line it says after its icon, or null for none. Returns whether that changed.</summary>
        internal bool Write(string line)
        {
            if (line == _says)
            {
                return false;
            }

            _says = line;
            return true;
        }

        /// <summary>Draws its shadow with <paramref name="material" />, so it falls as far as the holder's own ribbon's.</summary>
        internal void ShadeWith(Material material)
        {
            _ribbonShadow.material = material;
        }

        /// <summary>Shows or hides it; one that comes into sight fades in when <paramref name="fade" /> is set.</summary>
        internal void Show(bool shown, bool fade)
        {
            var appears = shown && !gameObject.activeSelf;
            gameObject.SetActive(shown);
            if (!appears)
            {
                return;
            }

            // The shadow is outside the group. A text's icon is a graphic of its own, made as the text is laid out, which
            // a fade of the text alone would miss.
            _ribbonShadow.CrossFadeAlpha(fade ? 0f : 1f, 0f, true);
            if (fade)
            {
                _ribbonShadow.CrossFadeAlpha(1f, _fadeSeconds, true);
                _group.alpha = 0f;
                _group.DOFade(1f, _fadeSeconds).SetUpdate(true).SetTarget(_group);
            }
        }

        /// <summary>
        ///     Its cloth, as long as its line needs up to <paramref name="longest" />, to stream between
        ///     <paramref name="left" /> and <paramref name="right" />. It must be showing, as its line is laid out.
        /// </summary>
        internal RibbonCloth NewCloth(float longest, float left, float right)
        {
            _writing.Write(_says, null, _icon);
            var cloth = new RibbonCloth(_cloth, _writing.Layout(_cloth.Height, longest));
            cloth.SetRoom(left, right);
            return cloth;
        }

        internal void Draw(RibbonCloth cloth)
        {
            _line.Draw(cloth);
            _ribbon.Draw(cloth);
            _ribbonShadow.Draw(cloth);
            _writing.Bend(cloth);
        }

        private void ShowShadow(bool shown)
        {
            if (_ribbonShadow != null)
            {
                _ribbonShadow.enabled = shown;
            }
        }
    }
}
